import type { CvDocument } from "./CvDocument";

/** Une ligne du résumé du CV : la section, son nombre d'entrées et un aperçu. */
export interface CvOverviewRow {
  section: "experiences" | "educations" | "skills" | "languages";
  count: number;
  detail: string;
}

const hasText = (value: string) => value.trim().length > 0;
const join = (...parts: string[]) => parts.filter(hasText).join(", ");

/**
 * E08 : une ligne par section remplie, pour lire le CV d'un coup d'œil. Le
 * poste le plus récent est le premier de la liste.
 */
export const cvOverviewRows = (cv: CvDocument): CvOverviewRow[] => {
  const rows: CvOverviewRow[] = [];
  const [latest] = cv.experiences;
  if (latest)
    rows.push({
      section: "experiences",
      count: cv.experiences.length,
      detail: join(latest.title, latest.company),
    });
  const [education] = cv.educations;
  if (education)
    rows.push({
      section: "educations",
      count: cv.educations.length,
      detail: join(education.degree, education.year),
    });
  const skills = cv.skills.filter(hasText);
  if (skills.length > 0)
    rows.push({
      section: "skills",
      count: skills.length,
      detail: skills.slice(0, 3).join(", "),
    });
  const languages = cv.languages.filter((l) => hasText(l.name));
  if (languages.length > 0)
    rows.push({
      section: "languages",
      count: languages.length,
      detail: languages
        .map((l) => (hasText(l.level) ? `${l.name} ${l.level}` : l.name))
        .join(", "),
    });
  return rows;
};
