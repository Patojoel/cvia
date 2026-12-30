/** UC-102 : la description proposée par l'assistant. */
export interface ProjectDescription {
  id: string;
  status: "writing" | "ready" | "failed";
  errorCode: string | null;
  text: string | null;
}

export const DESCRIPTION_COST = 1;
export const NOTES_MIN = 30;
export const NOTES_MAX = 1500;

export const canRequestDescription = (title: string, notes: string): boolean =>
  title.trim().length > 0 && notes.trim().length >= NOTES_MIN;

/** Toutes les 2 s tant que le texte s'écrit (0 : plus de relecture). */
export const descriptionPollingInterval = (
  status: ProjectDescription["status"] | undefined,
): number => (status === undefined || status === "writing" ? 2000 : 0);

/** La description a échoué parce que l'assistant était en panne : on peut la redemander. */
export const canRewriteDescription = (errorCode: string | null): boolean =>
  [null, "AI_UNAVAILABLE", "AI_FAILED"].includes(errorCode);
