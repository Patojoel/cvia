import type { CvDocument } from "./CvDocument";

/** Les 9 sections du CV (CVG-01), dans l'ordre du parcours et de l'affichage. */
export const CV_SECTIONS = [
  "identity",
  "summary",
  "experiences",
  "educations",
  "skills",
  "languages",
  "projects",
  "volunteering",
  "interests",
] as const;

export type CvSection = (typeof CV_SECTIONS)[number];

/** Le nombre d'entrées remplies d'une section (identité : champs remplis ; résumé : 0 ou 1). */
export const sectionCount = (
  document: CvDocument,
  section: CvSection,
): number => {
  switch (section) {
    case "identity":
      return [
        document.identity.fullName,
        document.identity.headline,
        document.identity.city,
        document.identity.phone,
        document.identity.email,
      ].filter((v) => v.trim()).length;
    case "summary":
      return document.summary.trim() ? 1 : 0;
    default:
      return document[section].length;
  }
};

/** UC-045 : les informations facultatives remplies (informations personnelles et référents). */
export const extrasCount = (document: CvDocument): number =>
  [
    document.identity.birthDate,
    document.identity.nationality,
    document.identity.maritalStatus,
  ].filter((v) => v.trim()).length + document.referees.length;
