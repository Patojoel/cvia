import { skipToken } from "@reduxjs/toolkit/query";
import { useState } from "react";
import { useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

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
  const [idempotencyKey, setIdempotencyKey] = useState(generateUuid);
  const [draft, setDraft] = useState<string | null>(null);
  const [pending, setPending] = useState<Pending>(null);
  const [copied, setCopied] = useState(false);
  const [restoringId, setRestoringId] = useState<string | null>(null);
  const [error, setError] = useState<ErrorState | null>(null);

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
  const fail = (refusal: ErrorState | undefined) => {
    setPending(null);
    setError(refusal ?? { kind: "unknown" });
  };

  const request = async () => {
    setPending("request");
    setError(null);
    const result = await dispatch(
      requestCoverLetterAsync({ tailoredCvId, tone, idempotencyKey }),
    );
    if (!requestCoverLetterAsync.fulfilled.match(result))
      return fail(result.payload);
    setPending(null);
    setSheet(null);
    setDraft(null);
    setIdempotencyKey(generateUuid());
  };

  const save = async () => {
    if (!letter || draft === null || !isLetterBodyValid(draft)) return;
    setPending("save");
    setError(null);
    const result = await dispatch(
      editCoverLetterAsync({
        tailoredCvId,
        version: letter.version,
        body: draft,
      }),
    );
    if (!editCoverLetterAsync.fulfilled.match(result))
      return fail(result.payload);
    setPending(null);
    setDraft(null);
  };

  const download = async (kind: "pdf" | "docx") => {
    setPending(kind);
    setError(null);
    const result = await dispatch(
      downloadCoverLetterAsync({ tailoredCvId, kind }),
    );
    if (!downloadCoverLetterAsync.fulfilled.match(result))
      return fail(result.payload);
    setPending(null);
    saveFile(
      result.payload,
      `${fileBase}_${formatMessage({ id: "cvs.letter.fileSuffix" })}.${kind}`,
    );
  };

  const restore = async (versionId: string) => {
    setRestoringId(versionId);
    setPending("restore");
    setError(null);
    const result = await dispatch(
      restoreCoverLetterVersionAsync({ tailoredCvId, versionId }),
    );
    if (!restoreCoverLetterVersionAsync.fulfilled.match(result))
      return fail(result.payload);
    setPending(null);
    setSheet(null);
    setDraft(null);
  };

  const copy = async () => {
    if (!letter?.body) return;
    try {
      await navigator.clipboard.writeText(letter.body);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 2000);
    } catch {
      setError({ kind: "unknown" });
    }
  };

  const openRequest = () => {
    setError(null);
    setTone(letter?.tone ?? "formal");
    setSheet("request");
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: letterQuery.isLoading || cvQuery.isLoading,
    isError: letterQuery.isError && !hasNoLetter && !letter,
    loadError,
    isRetrying: letterQuery.isFetching,
    retry: () => void letterQuery.refetch(),
    cvTitle: cvQuery.data?.title ?? "",
    cvHref: candidatePaths.tailoredCv(tailoredCvId),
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
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    isConflict: error?.code === "CONCURRENCY_CONFLICT",
    edit: {
      isEditing: draft !== null,
      draft: draft ?? "",
      max: LETTER_MAX,
      isValid: draft !== null && isLetterBodyValid(draft),
      isChanged: draft !== null && draft.trim() !== (letter?.body ?? ""),
      start: () => {
        setError(null);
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
      setOpen: (open: boolean) => (open ? openRequest() : setSheet(null)),
      tone,
      chooseTone: (value: string) => {
        if (isLetterTone(value)) setTone(value);
      },
      cost: LETTER_COST,
      balance: balance ?? null,
      canAfford,
      creditsHref: candidatePaths.credits,
      confirm: () => void request(),
    },
    versionsSheet: {
      isOpen: sheet === "versions",
      open: () => {
        setError(null);
        setSheet("versions");
      },
      setOpen: (open: boolean) => setSheet(open ? "versions" : null),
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
