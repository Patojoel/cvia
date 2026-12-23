/** UC-065 : pourquoi une version existe. */
export type CvVersionReason =
  "generated" | "copied" | "edited" | "restored" | "updated";

/** UC-065 : une version d'un CV adapté ou de sa lettre (20 gardées, les plus récentes en haut). */
export interface CvVersion {
  id: string;
  reason: CvVersionReason;
  /** Lettre seulement : le ton de cette version ; vide pour un CV. */
  tone: string;
  createdAt: string;
}

const REASONS: readonly CvVersionReason[] = [
  "generated",
  "copied",
  "edited",
  "restored",
  "updated",
];

/** Une raison inconnue de l'API se lit « modifiée ». */
export const versionReasonOf = (value: string): CvVersionReason =>
  REASONS.find((reason) => reason === value) ?? "edited";

/** UC-065 R3 : la version en haut est le contenu actuel ; on revient aux autres. */
export const canRestoreVersion = (
  versions: readonly CvVersion[],
  versionId: string,
): boolean => versions.length > 1 && versions[0]?.id !== versionId;
