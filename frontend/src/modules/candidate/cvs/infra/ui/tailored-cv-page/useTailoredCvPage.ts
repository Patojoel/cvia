import { skipToken } from "@reduxjs/toolkit/query";
import { useRef, useState } from "react";
import { useLocation, useNavigate, useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { announceSuccess } from "@/app/store/toast-announce";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import {
  cvFileName,
  type CvFileKind,
  type CvRenderOptions,
} from "@/modules/candidate/documents/models/CvLayout";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";
import { downloadCvDocumentAsync } from "@/modules/candidate/documents/usecases/download-cv-document/DownloadCvDocumentAsync";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { useApplyResume } from "../../../../applications/infra/ui/components/useApplyResume";
import { useOfferApplication } from "../../../../applications/infra/ui/components/useOfferApplication";
import { candidatePaths } from "../../../../routes/candidateRoutes";
import { canRestoreVersion } from "../../../models/CvVersion";
import { tailoringReview } from "../../../models/scores";
import {
  isTailoredTitleValid,
  scoreTone,
  TAILORED_TITLE_MAX,
  tailoredPollingInterval,
} from "../../../models/TailoredCv";
import {
  countChanges,
  presentChanges,
  type ChangeGroup,
} from "../../../models/Tailoring";
import { deleteTailoredCvAsync } from "../../../usecases/delete-tailored-cv/DeleteTailoredCvAsync";
import { duplicateTailoredCvAsync } from "../../../usecases/duplicate-tailored-cv/DuplicateTailoredCvAsync";
import { renameTailoredCvAsync } from "../../../usecases/rename-tailored-cv/RenameTailoredCvAsync";
import { restoreTailoredCvVersionAsync } from "../../../usecases/restore-tailored-cv-version/RestoreTailoredCvVersionAsync";
import {
  tailoredCvsApi,
  useGetMyTailoredCvQuery,
  useListMyVersionsQuery,
} from "../../api/tailoredCvsApi";
import { cvsErrorMessage, failedJobMessage } from "../cvsErrorMessage";
import { usePushToGlobal } from "../push-to-global/usePushToGlobal";
import { useTailoredCvScore } from "../score/useTailoredCvScore";
import { useLiveTailoring } from "./useLiveTailoring";
import { useTailoredRetry } from "./useTailoredRetry";

type Sheet = "rename" | "delete" | "versions" | null;

/** Enregistre le fichier sur l'appareil par un lien temporaire, libéré après 1 min. */
const saveFile = (url: string, name: string) => {
  const link = document.createElement("a");
  link.href = url;
  link.download = name;
  link.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
};

/**
 * E11, E12 (UC-060, UC-061, UC-069) : le CV adapté se relit toutes les 2 s
 * pendant sa génération, suivie en direct ; prêt, son aperçu, le score avant et
 * après (UC-094), ce qui l'a fait monter et ce qui bloque encore, le PDF et le Word, et Renommer,
 * Dupliquer, Supprimer.
 */
export function useTailoredCvPage() {
  // 1. Paramètres et outils
  const { tailoredCvId = "" } = useParams();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const location = useLocation();
  const { formatMessage, formatDate } = useI18n();
  const resume = useApplyResume();

  // 2. Lectures
  const cached =
    tailoredCvsApi.endpoints.getMyTailoredCv.useQueryState(tailoredCvId);
  const query = useGetMyTailoredCvQuery(tailoredCvId, {
    pollingInterval: tailoredPollingInterval(cached.data),
  });
  const cv = query.data;
  const application = useOfferApplication(cv?.offerId ?? "", tailoredCvId);
  const paper = useCvPaperSettings();
  const live = useLiveTailoring(cv);
  const aiRetry = useTailoredRetry(tailoredCvId, cv);
  const isReady = cv?.status === "ready" && !!cv.document;

  // UC-097 R5 : sans offre, ni score, ni lettre, ni candidature.
  const offerId = cv?.offerId ?? null;
  const hasOffer = offerId !== null;

  const score = useTailoredCvScore(tailoredCvId, isReady && hasOffer);

  // 3. État local
  const [sheet, setSheet] = useState<Sheet>(null);
  // UC-066 : un CV adapté qu'on vient d'enregistrer propose ses ajouts au CV global.
  const [justSaved] = useState(
    (location.state as { saved?: boolean } | null)?.saved === true,
  );
  const versionsQuery = useListMyVersionsQuery(
    isReady && sheet === "versions"
      ? { tailoredCvId, letter: false }
      : skipToken,
  );
  const push = usePushToGlobal(
    cv?.document ?? null,
    // Un texte traduit ne remonte pas dans le CV global, écrit dans l'autre langue.
    justSaved && isReady && !cv?.isTranslation,
  );
  const [previewOpen, setPreviewOpen] = useState(false);
  const [title, setTitle] = useState("");
  const [pending, setPending] = useState<
    CvFileKind | "rename" | "duplicate" | "delete" | "restore" | null
  >(null);
  const [restoringId, setRestoringId] = useState<string | null>(null);
  // L'échec d'une action, et laquelle : « Réessayer » la refait.
  const [failed, setFailed] = useState<{
    kind: NonNullable<typeof pending>;
    error: ErrorState;
  } | null>(null);
  const copy = useRef<string | null>(null);

  // 4. Valeurs dérivées : les titres du CV dans sa langue (R7).
  const options: CvRenderOptions | null =
    paper.options && cv ? { ...paper.options, language: cv.language } : null;
  const fullName = cv?.document?.identity.fullName ?? "";
  // Un texte modifié ou repris depuis n'est plus un changement à relire.
  const changes =
    cv?.document && hasOffer ? presentChanges(cv.document, cv.changes) : [];

  const { gains, blockers } = tailoringReview(score.before, score.after);

  // 5. Actions
  const run = async <T>(
    kind: NonNullable<typeof pending>,
    action: () => Promise<
      { ok: true; value: T } | { ok: false; error?: ErrorState }
    >,
  ): Promise<T | null> => {
    setPending(kind);
    setFailed(null);
    const result = await action();
    setPending(null);
    if (result.ok) return result.value;
    setFailed({ kind, error: result.error ?? { kind: "unknown" } });
    return null;
  };

  const download = async (kind: CvFileKind) => {
    if (!options) return;
    const url = await run(kind, async () => {
      const result = await dispatch(
        downloadCvDocumentAsync({ kind, ...options, tailoredCvId }),
      );
      return downloadCvDocumentAsync.fulfilled.match(result)
        ? { ok: true, value: result.payload.url }
        : { ok: false, error: result.payload };
    });
    if (!url) return;
    saveFile(url, cvFileName(fullName, kind));
    // Le même fichier se prépare aussi en silence ailleurs : l'annonce est ici.
    announceSuccess({ id: "success.cvDownloaded" });
  };

  const rename = async () => {
    if (!cv || !isTailoredTitleValid(title)) return;
    const done = await run("rename", async () => {
      const result = await dispatch(
        renameTailoredCvAsync({
          tailoredCvId,
          version: cv.version,
          title: title.trim(),
        }),
      );
      return renameTailoredCvAsync.fulfilled.match(result)
        ? { ok: true, value: true }
        : { ok: false, error: result.payload };
    });
    if (done) setSheet(null);
  };

  const duplicate = async () => {
    // La même copie tant qu'elle n'a pas abouti : pas de doublon.
    const copyId = (copy.current ??= generateUuid());
    const done = await run("duplicate", async () => {
      const result = await dispatch(
        duplicateTailoredCvAsync({ tailoredCvId, copyId }),
      );
      return duplicateTailoredCvAsync.fulfilled.match(result)
        ? { ok: true, value: true }
        : { ok: false, error: result.payload };
    });
    if (!done) return;
    copy.current = null;
    void navigate(candidatePaths.tailoredCv(copyId));
  };

  const remove = async () => {
    const done = await run("delete", async () => {
      const result = await dispatch(deleteTailoredCvAsync({ tailoredCvId }));
      return deleteTailoredCvAsync.fulfilled.match(result)
        ? { ok: true, value: true }
        : { ok: false, error: result.payload };
    });
    if (done) void navigate(candidatePaths.cvs, { replace: true });
  };

  const restore = async (versionId: string) => {
    setRestoringId(versionId);
    const done = await run("restore", async () => {
      const result = await dispatch(
        restoreTailoredCvVersionAsync({ tailoredCvId, versionId }),
      );
      return restoreTailoredCvVersionAsync.fulfilled.match(result)
        ? { ok: true, value: true }
        : { ok: false, error: result.payload };
    });
    if (done) setSheet(null);
  };

  /** Fermer une feuille abandonne son action : son échec ne reste pas. */
  const openSheet = (next: Sheet) => {
    setFailed(null);
    if (next === "rename") setTitle(cv?.title ?? "");
    setSheet(next);
  };

  /** La même action, avec ce qui est à l'écran maintenant. */
  const actions: Record<NonNullable<typeof pending>, () => void> = {
    pdf: () => void download("pdf"),
    docx: () => void download("docx"),
    rename: () => void rename(),
    duplicate: () => void duplicate(),
    delete: () => void remove(),
    restore: () => {
      if (restoringId) void restore(restoringId);
    },
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: query.isLoading,
    isError: query.isError && !cv,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    /** L'écriture en direct, puis ses changements qui se dévoilent. */
    live,
    title: cv?.title ?? "",
    leaveHref: candidatePaths.cvs,
    failure:
      cv?.status === "failed"
        ? failedJobMessage(cv.errorCode, formatMessage)
        : null,
    offerHref:
      offerId && !cv?.isTranslation
        ? candidatePaths.offer(offerId)
        : candidatePaths.cvs,
    hasOffer,
    aiRetry,
    language: cv?.language ?? "fr",
    isTranslation: cv?.isTranslation === true,
    isTranslating: cv?.status === "generating" && cv.isTranslation,
    cv: isReady ? cv : null,
    /** UC-090 : postuler avec ce CV, ou la candidature déjà partie. */
    application,
    /** UC-114 : venu du parcours pour postuler, y revenir ; sinon `null`. */
    resumeHref: resume.href,
    editHref: resume.keep(candidatePaths.tailoredCvEdit(tailoredCvId)),
    askedLinks: {
      sites: isReady ? cv.askedLinks : [],
      addHref: resume.keep(candidatePaths.tailoredCvEdit(tailoredCvId)),
      addState: { open: ["identity"] },
    },
    letterHref: resume.keep(candidatePaths.tailoredCvLetter(tailoredCvId)),
    push,
    document: cv?.document ?? null,
    createdOn: cv ? formatDate(cv.createdAt, { dateStyle: "long" }) : "",
    score,
    scoreBefore: score.before?.value ?? null,
    /** R7 : « contre N avant » seulement quand le score a monté. */
    hasGained:
      score.value !== null &&
      score.before !== null &&
      score.value > score.before.value,
    isGoodFit: score.value !== null && scoreTone(score.value) === "success",
    gains,
    blockers,
    /** « Je l'ai déjà fait » : les questions de l'offre, pour ce qui est absent. */
    questionsHref:
      offerId &&
      cv &&
      blockers.some((row) => row.kind === "demand" && row.mark === "absent")
        ? candidatePaths.offerQuestions(offerId, { language: cv.language })
        : null,
    changes: {
      total: changes.length,
      counts: countChanges(changes),
      hrefOf: (group?: ChangeGroup) =>
        candidatePaths.tailoredCvChanges(tailoredCvId, group),
    },
    paper: { options, style: paper.style, photoVersion: paper.photoVersion },
    preview: { isOpen: previewOpen, setOpen: setPreviewOpen },
    pending,
    errorMessage: failed ? cvsErrorMessage(failed.error, formatMessage) : null,
    retryAction:
      failed && canRetry(failed.error) ? actions[failed.kind] : undefined,
    downloadPdf: () => void download("pdf"),
    downloadWord: () => void download("docx"),
    duplicate: () => void duplicate(),
    rename: {
      isOpen: sheet === "rename",
      open: () => openSheet("rename"),
      setOpen: (open: boolean) => {
        if (open) openSheet("rename");
        else openSheet(null);
      },
      title,
      setTitle,
      max: TAILORED_TITLE_MAX,
      isValid: isTailoredTitleValid(title),
      confirm: () => void rename(),
    },
    versions: {
      isOpen: sheet === "versions",
      open: () => openSheet("versions"),
      setOpen: (open: boolean) => openSheet(open ? "versions" : null),
      isLoading: versionsQuery.isLoading,
      rows: (versionsQuery.data ?? []).map((version) => ({
        id: version.id,
        reason: version.reason,
        date: formatDate(version.createdAt, {
          dateStyle: "short",
          timeStyle: "short",
        }),
        canRestore: canRestoreVersion(versionsQuery.data ?? [], version.id),
      })),
      /** La ligne en train de revenir. */
      restoringId: pending === "restore" ? restoringId : null,
      restore: (versionId: string) => void restore(versionId),
    },
    remove: {
      isOpen: sheet === "delete",
      open: () => openSheet("delete"),
      setOpen: (open: boolean) => openSheet(open ? "delete" : null),
      confirm: () => void remove(),
    },
  };
}

export type TailoredCvPageBehavior = ReturnType<typeof useTailoredCvPage>;
