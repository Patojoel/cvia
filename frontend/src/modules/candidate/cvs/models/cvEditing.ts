import { emptyCvDocument, type CvDocument } from "./CvDocument";
import { CV_SECTIONS, type CvSection } from "./CvSections";
import { IMPROVABLE_SECTIONS, type ImprovableSection } from "./cvImprovement";

/** Les sections de l'aperçu (voir `CvPaper`) ; `header` : le nom, le poste, le contact. */
export type EditedSection =
  | "header"
  | "summary"
  | "experiences"
  | "educations"
  | "skills"
  | "languages"
  | "projects"
  | "volunteering"
  | "interests"
  | "personalDetails"
  | "referees";

const LISTS = [
  "summary",
  "experiences",
  "educations",
  "skills",
  "languages",
  "projects",
  "volunteering",
  "interests",
  "referees",
] as const;

/** La section que la dernière frappe a changée, pour l'encadrer dans l'aperçu. */
export const changedSection = (
  previous: CvDocument,
  next: CvDocument,
): EditedSection | null => {
  if (previous.identity !== next.identity) {
    const before = previous.identity;
    const after = next.identity;
    return before.birthDate !== after.birthDate ||
      before.nationality !== after.nationality ||
      before.maritalStatus !== after.maritalStatus
      ? "personalDetails"
      : "header";
  }
  if (previous.links !== next.links) return "header";
  return LISTS.find((key) => previous[key] !== next[key]) ?? null;
};

/** Une copie gardée sur le téléphone, faite sur une version lue du CV. */
export interface UnsavedCv {
  version: number;
  document: CvDocument;
}

/**
 * La copie locale ne se reprend que si elle part de la version enregistrée :
 * sinon le CV a changé ailleurs et la copie est dépassée. Une copie faite par
 * une version plus ancienne de l'application reçoit les rubriques nées depuis.
 */
export const usableUnsavedCv = (
  stored: UnsavedCv | null,
  serverVersion: number,
): CvDocument | null =>
  stored && stored.version === serverVersion
    ? { ...emptyCvDocument(), ...stored.document }
    : null;

/**
 * Ce que l'éditeur fait en arrivant (état de navigation) : ouvrir une
 * section (un conseil du score), ou demander une amélioration (UC-047).
 * Seules les valeurs connues sont gardées.
 */
export interface EditorRequest {
  open: CvSection[];
  improve: ImprovableSection[] | null;
}

const known = <T extends string>(values: readonly T[], asked: unknown): T[] =>
  Array.isArray(asked) ? values.filter((v) => asked.includes(v)) : [];

export const editorRequestOf = (state: unknown): EditorRequest => {
  const asked =
    typeof state === "object" && state !== null
      ? (state as { open?: unknown; improve?: unknown })
      : {};
  const improve = known(IMPROVABLE_SECTIONS, asked.improve);
  return {
    open: known(CV_SECTIONS, asked.open),
    improve: improve.length > 0 ? improve : null,
  };
};
