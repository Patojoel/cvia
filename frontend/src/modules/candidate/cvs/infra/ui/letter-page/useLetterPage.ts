import { skipToken } from "@reduxjs/toolkit/query";
import { useRef, useState } from "react";
import { useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { announceSuccess } from "@/app/store/toast-announce";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { useApplyResume } from "../../../../applications/infra/ui/components/useApplyResume";
import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  isLetterBodyValid,
  isLetterTone,
  LETTER_COST,
  LETTER_MAX,
  letterPollingInterval,
  whatsAppShareUrl,
  type LetterTone,
} from "../../../models/CoverLetter";
import { canRestoreVersion } from "../../../models/CvVersion";
import { downloadCoverLetterAsync } from "../../../usecases/download-cover-letter/DownloadCoverLetterAsync";
import { editCoverLetterAsync } from "../../../usecases/edit-cover-letter/EditCoverLetterAsync";
import { requestCoverLetterAsync } from "../../../usecases/request-cover-letter/RequestCoverLetterAsync";
import { restoreCoverLetterVersionAsync } from "../../../usecases/restore-cover-letter-version/RestoreCoverLetterVersionAsync";
import {
  tailoredCvsApi,
  useGetMyCoverLetterQuery,
  useGetMyTailoredCvQuery,
  useListMyVersionsQuery,
} from "../../api/tailoredCvsApi";
import { cvsErrorMessage, failedJobMessage } from "../cvsErrorMessage";

type Sheet = "request" | "versions" | null;
type Pending = "request" | "save" | "pdf" | "docx" | "restore" | null;

/** Enregistre le fichier sur l'appareil par un lien temporaire, libéré après 1 min. */
const saveFile = (url: string, name: string) => {
  const link = document.createElement("a");
  link.href = url;
  link.download = name;
  link.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
};

/**
 * UC-062 : la lettre d'un CV adapté. Sans lettre, la demander (ton, 2 crédits) ;
 * pendant l'écriture, la relire toutes les 2 s ; prête, la retoucher à la main,
 * la copier, la partager sur WhatsApp, la télécharger (PDF, Word), changer de
 * ton (nouvelle écriture payée) ou revenir à une version.
 */
export function useLetterPage() {
  // 1. Paramètres et outils
  const { tailoredCvId = "" } = useParams();
  const dispatch = useAppDispatch();
  const { formatMessage, formatDate } = useI18n();
  const resume = useApplyResume();

  // 2. Lectures : la lettre (404 tant qu'aucune n'a été demandée), le CV, le solde, les versions.
  const cvQuery = useGetMyTailoredCvQuery(tailoredCvId);
  const cached =
    tailoredCvsApi.endpoints.getMyCoverLetter.useQueryState(tailoredCvId);
  const letterQuery = useGetMyCoverLetterQuery(tailoredCvId, {
    pollingInterval: letterPollingInterval(cached.data),
  });
  const letter = letterQuery.data;
  const creditsQuery = useGetMyCreditsQuery();
  const versionsQuery = useListMyVersionsQuery(
    letter?.body ? { tailoredCvId, letter: true } : skipToken,
  );

  // 3. État local
  const [sheet, setSheet] = useState<Sheet>(null);
  const [tone, setTone] = useState<LetterTone>("formal");
  // Une clé par ton, gardée tant que la demande n'a pas abouti.
  const keys = useRef(new Map<LetterTone, string>());
  const [draft, setDraft] = useState<string | null>(null);
  const [pending, setPending] = useState<Pending>(null);
  const [copied, setCopied] = useState(false);
  const [restoringId, setRestoringId] = useState<string | null>(null);
  // L'échec d'une action, et laquelle : « Réessayer » la refait.
  const [failed, setFailed] = useState<{
    action: NonNullable<Pending> | "copy";
    error: ErrorState;
  } | null>(null);

  // 4. Valeurs dérivées
  const loadError = letterQuery.error;
  const hasNoLetter =
    !!loadError && "kind" in loadError && loadError.kind === "notFound";
  const balance = creditsQuery.data?.balance;
  const canAfford = (balance ?? 0) >= LETTER_COST;
  const versions = versionsQuery.data ?? [];
  const fullName = cvQuery.data?.document?.identity.fullName ?? "";
  const fileBase =
    fullName
      .normalize("NFD")
      .replace(/\p{Mn}/gu, "")
      .replace(/[^A-Za-z0-9]+/g, "_")
      .replace(/^_|_$/g, "") || "Lettre";

  // 5. Actions
  const fail = (
    action: NonNullable<Pending>,
    refusal: ErrorState | undefined,
  ) => {
    setPending(null);
    setFailed({ action, error: refusal ?? { kind: "unknown" } });
  };

  const request = async (wanted: LetterTone = tone) => {
    const idempotencyKey = keys.current.get(wanted) ?? generateUuid();
    keys.current.set(wanted, idempotencyKey);
    setPending("request");
    setFailed(null);
    const result = await dispatch(
      requestCoverLetterAsync({ tailoredCvId, tone: wanted, idempotencyKey }),
    );
    if (!requestCoverLetterAsync.fulfilled.match(result))
      return fail("request", result.payload);
    setPending(null);
    setSheet(null);
    setDraft(null);
    keys.current.delete(wanted);
  };

  const save = async () => {
    if (!letter || draft === null || !isLetterBodyValid(draft)) return;
    setPending("save");
    setFailed(null);
    const result = await dispatch(
      editCoverLetterAsync({
        tailoredCvId,
        version: letter.version,
        body: draft,
      }),
    );
    if (!editCoverLetterAsync.fulfilled.match(result))
      return fail("save", result.payload);
    setPending(null);
    setDraft(null);
  };

  const download = async (kind: "pdf" | "docx") => {
    setPending(kind);
    setFailed(null);
    const result = await dispatch(
      downloadCoverLetterAsync({ tailoredCvId, kind }),
    );
    if (!downloadCoverLetterAsync.fulfilled.match(result))
      return fail(kind, result.payload);
    setPending(null);
    saveFile(
      result.payload,
      `${fileBase}_${formatMessage({ id: "cvs.letter.fileSuffix" })}.${kind}`,
    );
    // La lettre se prépare aussi en silence pour l'envoi : l'annonce est ici.
    announceSuccess({ id: "success.letterDownloaded" });
  };

  const restore = async (versionId: string) => {
    setRestoringId(versionId);
    setPending("restore");
    setFailed(null);
    const result = await dispatch(
      restoreCoverLetterVersionAsync({ tailoredCvId, versionId }),
    );
    if (!restoreCoverLetterVersionAsync.fulfilled.match(result))
      return fail("restore", result.payload);
    setPending(null);
    setSheet(null);
    setDraft(null);
  };

  const copy = async () => {
    if (!letter?.body) return;
    setFailed(null);
    try {
      await navigator.clipboard.writeText(letter.body);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 2000);
    } catch {
      setFailed({ action: "copy", error: { kind: "unknown" } });
    }
  };

  const openRequest = () => {
    setFailed(null);
    setTone(letter?.tone ?? "formal");
    setSheet("request");
  };

  /** Fermer une feuille abandonne son action : son échec ne reste pas. */
  const closeSheet = () => {
    setFailed(null);
    setSheet(null);
  };

  /** La même action, avec ce qui est à l'écran maintenant. */
  const actions: Record<NonNullable<Pending> | "copy", () => void> = {
    request: () => void request(),
    save: () => void save(),
    pdf: () => void download("pdf"),
    docx: () => void download("docx"),
    copy: () => void copy(),
    restore: () => {
      if (restoringId) void restore(restoringId);
    },
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: letterQuery.isLoading || cvQuery.isLoading,
    isError: letterQuery.isError && !hasNoLetter && !letter,
    loadError,
    isRetrying: letterQuery.isFetching,
    retry: () => void letterQuery.refetch(),
    cvTitle: cvQuery.data?.title ?? "",
    cvHref: resume.keep(candidatePaths.tailoredCv(tailoredCvId)),
    cvReady: cvQuery.data?.status === "ready",
    hasNoLetter,
    isWriting: letter?.status === "writing",
    /** La dernière demande a échoué ; crédits rendus. */
    failure:
      letter?.errorCode != null
        ? failedJobMessage(letter.errorCode, formatMessage)
        : null,
    body: letter?.body ?? null,
    /** La lettre se lit : ni absente, ni en cours, ni en échec. */
    isReady: !!letter?.body && letter.status !== "writing",
    letterTone: letter?.tone ?? "formal",
    updatedOn: letter
      ? formatDate(letter.updatedAt, { dateStyle: "long" })
      : "",
    pending,
    errorMessage: failed ? cvsErrorMessage(failed.error, formatMessage) : null,
    isConflict: failed?.error.code === "CONCURRENCY_CONFLICT",
    retryAction:
      failed && canRetry(failed.error) ? actions[failed.action] : undefined,
    /** La dernière écriture a échoué : la redemander avec son ton. */
    writeAgain: {
      cost: LETTER_COST,
      sending: pending === "request",
      run: () => void request(letter?.tone ?? "formal"),
    },
    edit: {
      isEditing: draft !== null,
      draft: draft ?? "",
      max: LETTER_MAX,
      isValid: draft !== null && isLetterBodyValid(draft),
      isChanged: draft !== null && draft.trim() !== (letter?.body ?? ""),
      start: () => {
        setFailed(null);
        setDraft(letter?.body ?? "");
      },
      change: (value: string) => setDraft(value.slice(0, LETTER_MAX)),
      cancel: () => setDraft(null),
      save: () => void save(),
    },
    copied,
    copy: () => void copy(),
    shareHref: letter?.body ? whatsAppShareUrl(letter.body) : null,
    downloadPdf: () => void download("pdf"),
    downloadWord: () => void download("docx"),
    requestSheet: {
      isOpen: sheet === "request",
      open: openRequest,
      setOpen: (open: boolean) => (open ? openRequest() : closeSheet()),
      tone,
      chooseTone: (value: string) => {
        if (isLetterTone(value)) setTone(value);
      },
      cost: LETTER_COST,
      balance: balance ?? null,
      canAfford,
      confirm: () => void request(),
    },
    versionsSheet: {
      isOpen: sheet === "versions",
      open: () => {
        setFailed(null);
        setSheet("versions");
      },
      setOpen: (open: boolean) => (open ? setSheet("versions") : closeSheet()),
      isLoading: versionsQuery.isLoading,
      rows: versions.map((version) => ({
        id: version.id,
        reason: version.reason,
        tone: isLetterTone(version.tone) ? version.tone : null,
        date: formatDate(version.createdAt, {
          dateStyle: "short",
          timeStyle: "short",
        }),
        canRestore: canRestoreVersion(versions, version.id),
      })),
      /** La ligne en train de revenir. */
      restoringId: pending === "restore" ? restoringId : null,
      restore: (versionId: string) => void restore(versionId),
    },
  };
}

export type LetterPageBehavior = ReturnType<typeof useLetterPage>;
