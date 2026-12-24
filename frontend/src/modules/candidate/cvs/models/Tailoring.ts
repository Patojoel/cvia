import type { CvDocument, CvLanguage, CvVolunteering } from "./CvDocument";
import type { AnswerLevel } from "./OfferComparison";

/** UC-069 R9 : les étapes de l'adaptation ; la relecture suit la dernière. */
export const TAILORING_STEPS = ["profile", "experiences", "skills"] as const;
export type TailoringStep = (typeof TAILORING_STEPS)[number];
export const TAILORING_STAGES = [...TAILORING_STEPS, "review"] as const;
export type TailoringStage = (typeof TAILORING_STAGES)[number];

export const TAILORING_SECTIONS = [
  "headline",
  "summary",
  "job_title",
  "mission",
  "skills",
  "educations",
  "projects",
  "volunteering",
  "languages",
  "interests",
] as const;
export type TailoringSection = (typeof TAILORING_SECTIONS)[number];

/** UC-069 R10 : un changement, avec sa raison (une demande de l'offre ou une réponse). */
export interface TailoringChange {
  section: TailoringSection;
  /** Le poste, pour une mission ou un intitulé. */
  entry: number;
  /** Vide : la ligne n'était pas dans l'ancien CV. */
  before: string[];
  after: string[];
  demand: string | null;
  answer: AnswerLevel | null;
}

export const CHANGE_GROUPS = ["top", "experience", "skills", "other"] as const;
export type ChangeGroup = (typeof CHANGE_GROUPS)[number];

const GROUPS: Record<TailoringSection, ChangeGroup> = {
  headline: "top",
  summary: "top",
  job_title: "experience",
  mission: "experience",
  skills: "skills",
  educations: "other",
  projects: "other",
  volunteering: "other",
  languages: "other",
  interests: "other",
};

export const groupOf = (section: TailoringSection): ChangeGroup =>
  GROUPS[section];

/** L'étape affichée : la première qui n'est pas finie, puis la relecture. */
export const currentStage = (steps: readonly TailoringStep[]): TailoringStage =>
  TAILORING_STEPS.find((step) => !steps.includes(step)) ?? "review";

/** Le moment où un groupe se dévoile, dans l'ordre des étapes. */
export const REVEAL_BEATS: Record<ChangeGroup, number> = {
  top: 0,
  experience: 1,
  skills: 2,
  other: 2,
};
export const LAST_BEAT = 3;

const languageText = (language: CvLanguage) =>
  language.level ? `${language.name} (${language.level})` : language.name;
const volunteeringText = (item: CvVolunteering) =>
  item.description ? `${item.role} : ${item.description}` : item.role;

const sameTexts = (a: readonly string[], b: readonly string[]) =>
  a.length === b.length && a.every((text, index) => text === b[index]);

/** Ce que la section dit aujourd'hui dans le CV, comme l'API la montre dans un changement. */
const textsOf = (document: CvDocument, change: TailoringChange): string[] => {
  switch (change.section) {
    case "headline":
      return [document.identity.headline];
    case "summary":
      return [document.summary];
    case "job_title":
      return [document.experiences[change.entry]?.title ?? ""];
    case "mission":
      return document.experiences[change.entry]?.missions ?? [];
    case "skills":
      return document.skills;
    case "educations":
      return document.educations.map((item) => item.degree);
    case "projects":
      return document.projects.map((item) => item.description);
    case "volunteering":
      return document.volunteering.map(volunteeringText);
    case "languages":
      return document.languages.map(languageText);
    case "interests":
      return document.interests;
  }
};

/** Les changements encore dans le CV : un texte modifié ou repris depuis n'en est plus un. */
export const presentChanges = (
  document: CvDocument,
  changes: readonly TailoringChange[],
): TailoringChange[] =>
  changes.filter((change) => {
    const texts = textsOf(document, change);
    return change.section === "mission"
      ? change.after.every((text) => texts.includes(text))
      : sameTexts(texts, change.after);
  });

/** UC-069 R11 : « Garder l'ancien » sur un changement, à partir du CV d'origine. */
const keepOriginal = (
  document: CvDocument,
  original: CvDocument,
  change: TailoringChange,
): CvDocument => {
  switch (change.section) {
    case "headline":
      return {
        ...document,
        identity: {
          ...document.identity,
          headline: original.identity.headline,
        },
      };
    case "job_title":
    case "mission":
      return {
        ...document,
        experiences: document.experiences.map((job, index) => {
          if (index !== change.entry) return job;
          if (change.section === "job_title")
            return { ...job, title: change.before[0] ?? job.title };
          return {
            ...job,
            missions: job.missions.flatMap((mission) =>
              mission === change.after[0] ? change.before : [mission],
            ),
          };
        }),
      };
    default:
      return { ...document, [change.section]: original[change.section] };
  }
};

/** Le CV à enregistrer, avec l'ancien texte des changements refusés. */
export const keepOriginals = (
  document: CvDocument,
  original: CvDocument,
  refused: readonly TailoringChange[],
): CvDocument =>
  refused.reduce(
    (result, change) => keepOriginal(result, original, change),
    document,
  );

/** Une liste qui a les mêmes éléments : seul l'ordre a changé. */
export const isReordered = (change: TailoringChange): boolean =>
  change.before.length > 1 &&
  sameTexts([...change.before].sort(), [...change.after].sort());

export type ChangeReason =
  | { kind: "demand"; demand: string }
  | { kind: "answer"; level: AnswerLevel }
  | { kind: "title" }
  | { kind: "focus" }
  | { kind: "order" }
  | { kind: "clearer" };

/** Pourquoi ce changement : la réponse du candidat, la demande de l'offre, ou la forme. */
export const reasonOf = (change: TailoringChange): ChangeReason => {
  if (change.answer) return { kind: "answer", level: change.answer };
  if (change.demand) return { kind: "demand", demand: change.demand };
  if (change.section === "headline") return { kind: "title" };
  if (change.section === "summary") return { kind: "focus" };
  if (change.section === "skills" || isReordered(change))
    return { kind: "order" };
  return { kind: "clearer" };
};

export interface ChangeCount {
  group: ChangeGroup;
  total: number;
  /** Les lignes qui n'étaient pas dans l'ancien CV. */
  added: number;
}

/** Combien de changements par partie, les parties sans changement en moins. */
export const countChanges = (
  changes: readonly TailoringChange[],
): ChangeCount[] =>
  CHANGE_GROUPS.map((group) => {
    const own = changes.filter((change) => groupOf(change.section) === group);
    return {
      group,
      total: own.length,
      added: own.filter((change) => change.before.length === 0).length,
    };
  }).filter((count) => count.total > 0);
