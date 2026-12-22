import type { CvDocument } from "./CvDocument";

export type ReviewPoint =
  | { kind: "identity"; field: "fullName" | "headline" | "city" }
  | { kind: "experienceStart"; index: number }
  | { kind: "summary" };

/**
 * UC-034 (E07) : ce qui manque après un import et mérite un coup d'œil avant
 * d'enregistrer. Indicatif : rien n'empêche d'enregistrer.
 */
export const pointsToCheck = (document: CvDocument): ReviewPoint[] => {
  const points: ReviewPoint[] = [];
  for (const field of ["fullName", "headline", "city"] as const) {
    if (!document.identity[field].trim())
      points.push({ kind: "identity", field });
  }
  document.experiences.forEach((experience, index) => {
    if (!experience.start.trim())
      points.push({ kind: "experienceStart", index });
  });
  if (!document.summary.trim()) points.push({ kind: "summary" });
  return points;
};
