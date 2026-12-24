import type { CvDocument } from "./CvDocument";

/** Une ligne du résumé du CV : la section, son nombre d'entrées et un aperçu. */
export interface CvOverviewRow {
  section: "experiences" | "educations" | "skills" | "languages" | "projects";
  /** 0 : rien pour le moment, la ligne propose d'ajouter. */
  count: number;
  detail: string;
}

const hasText = (value: string) => value.trim().length > 0;
const join = (...parts: string[]) => parts.filter(hasText).join(", ");

/**
 * E08 : une ligne par section, pour lire le CV d'un coup d'œil et voir ce qui
 * manque. Le poste le plus récent est le premier de la liste.
 */
export const cvOverviewRows = (cv: CvDocument): CvOverviewRow[] => {
  const [latest] = cv.experiences;
  const [education] = cv.educations;
  const skills = cv.skills.filter(hasText);
  const languages = cv.languages.filter(({ name }) => hasText(name));
  const projects = cv.projects.filter(({ name }) => hasText(name));

  return [
    {
      section: "experiences",
      count: cv.experiences.length,
      detail: latest ? join(latest.title, latest.company) : "",
    },
    {
      section: "educations",
      count: cv.educations.length,
      detail: education ? join(education.degree, education.year) : "",
    },
    {
      section: "skills",
      count: skills.length,
      detail: skills.slice(0, 3).join(", "),
    },
    {
      section: "languages",
      count: languages.length,
      detail: languages
        .map((l) => (hasText(l.level) ? `${l.name} ${l.level}` : l.name))
        .join(", "),
    },
    {
      section: "projects",
      count: projects.length,
      detail: projects.map(({ name }) => name).join(", "),
    },
  ];
};
