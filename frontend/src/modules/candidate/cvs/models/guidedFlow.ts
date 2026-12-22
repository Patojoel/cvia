import type { CvDocument } from "./CvDocument";
import { CV_SECTIONS, sectionCount, type CvSection } from "./CvSections";

/** UC-031 : une question par écran ; l'identité en a 4, chaque autre section 1. */
export const GUIDED_QUESTIONS = [
  "identity.fullName",
  "identity.headline",
  "identity.city",
  "identity.contact",
  "summary.text",
  "experiences.list",
  "educations.list",
  "skills.list",
  "languages.list",
  "projects.list",
  "volunteering.list",
  "interests.list",
] as const;

export type GuidedQuestion = (typeof GUIDED_QUESTIONS)[number];

/** L'écran de fin du parcours (« Créer mon CV »). */
export const FINISH_STEP = "finish" as const;

export type GuidedStep = GuidedQuestion | typeof FINISH_STEP;

/** Le coût de la création du CV global, débité à la fin seulement (R4). */
export const CV_CREATION_COST = 3;

export const sectionOf = (question: GuidedQuestion): CvSection =>
  question.split(".")[0] as CvSection;

/** La question enregistrée dans le brouillon, ou la première si elle est vide ou inconnue. */
export const resumeStep = (saved: string): GuidedStep =>
  saved === FINISH_STEP
    ? FINISH_STEP
    : (GUIDED_QUESTIONS.find((q) => q === saved) ?? GUIDED_QUESTIONS[0]);

export const nextStep = (step: GuidedStep): GuidedStep => {
  if (step === FINISH_STEP) return FINISH_STEP;
  const index = GUIDED_QUESTIONS.indexOf(step);
  return GUIDED_QUESTIONS[index + 1] ?? FINISH_STEP;
};

export const previousStep = (step: GuidedStep): GuidedStep | null => {
  const index =
    step === FINISH_STEP
      ? GUIDED_QUESTIONS.length
      : GUIDED_QUESTIONS.indexOf(step);
  return GUIDED_QUESTIONS[index - 1] ?? null;
};

export interface GuidedProgress {
  /** Section 1 à 9. */
  sectionNumber: number;
  sectionCount: number;
  section: CvSection;
  /** Question dans la section (1 à n). */
  questionNumber: number;
  questionCount: number;
  /** Part du parcours faite, de 0 à 100. */
  percent: number;
}

export const progressOf = (question: GuidedQuestion): GuidedProgress => {
  const section = sectionOf(question);
  const inSection = GUIDED_QUESTIONS.filter((q) => sectionOf(q) === section);
  return {
    sectionNumber: CV_SECTIONS.indexOf(section) + 1,
    sectionCount: CV_SECTIONS.length,
    section,
    questionNumber: inSection.indexOf(question) + 1,
    questionCount: inSection.length,
    percent: Math.round(
      (GUIDED_QUESTIONS.indexOf(question) / GUIDED_QUESTIONS.length) * 100,
    ),
  };
};

/** La première question d'une section, pour y revenir depuis l'écran de fin. */
export const firstQuestionOf = (section: CvSection): GuidedQuestion =>
  GUIDED_QUESTIONS.find((q) => sectionOf(q) === section) ?? GUIDED_QUESTIONS[0];

export interface SectionSummary {
  section: CvSection;
  count: number;
  /** Section vide : « Passée » (R3). */
  skipped: boolean;
}

/** L'écran de fin : chaque section, son nombre d'entrées, ou « Passée ». */
export const sectionSummaries = (document: CvDocument): SectionSummary[] =>
  CV_SECTIONS.map((section) => {
    const count = sectionCount(document, section);
    return { section, count, skipped: count === 0 };
  });

/** On ne crée pas un CV sans nom (`CV_DRAFT_INCOMPLETE`). */
export const canCompose = (document: CvDocument): boolean =>
  document.identity.fullName.trim().length > 0;

/** Le solde couvre-t-il le coût ? Sinon l'écran propose de recharger (R7). */
export const canAfford = (balance: number | undefined, cost: number): boolean =>
  balance !== undefined && balance >= cost;

/** Le solde après un achat, jamais sous zéro ; inconnu tant que le solde ne s'est pas lu. */
export const balanceAfter = (
  balance: number | undefined,
  cost: number,
): number | undefined =>
  balance === undefined ? undefined : Math.max(0, balance - cost);
