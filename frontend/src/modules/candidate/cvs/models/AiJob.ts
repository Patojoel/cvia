export type AiJobKind =
  "cv.import" | "cv.compose" | "cv.improve" | "photo.retouch" | "other";
export type AiJobStatus = "pending" | "succeeded" | "failed";

/** Une tâche IA payante (import, création du CV, retouche de la photo) et son statut déduit. */
export interface AiJob {
  id: string;
  kind: AiJobKind;
  status: AiJobStatus;
  errorCode: string | null;
}

export const AI_JOB_POLL_MS = 2000;

/** La tâche se relit tant qu'elle n'est pas terminée. */
export const aiJobPollingInterval = (job: AiJob | undefined): number =>
  job === undefined || job.status === "pending" ? AI_JOB_POLL_MS : 0;

export type AiJobDestination =
  | { to: "globalCv" }
  | { to: "importReview"; importId: string }
  | { to: "photoRetouch" }
  | null;

/** Où aller quand la tâche a réussi : le CV global, ou la vérification de l'import. */
export const aiJobDestination = (job: AiJob | undefined): AiJobDestination => {
  if (!job || job.status !== "succeeded") return null;
  if (job.kind === "cv.import") return { to: "importReview", importId: job.id };
  if (job.kind === "photo.retouch") return { to: "photoRetouch" };
  return { to: "globalCv" };
};

/**
 * Où « Réessayer » ramène après une tâche échouée : un fichier ou une photo se
 * redonne sur son écran. `null` : rien à refaire d'ici.
 */
export const aiJobRetryTarget = (
  job: AiJob | undefined,
): "import" | "retouch" | null =>
  job?.kind === "cv.import"
    ? "import"
    : job?.kind === "photo.retouch"
      ? "retouch"
      : null;
