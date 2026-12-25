import type { OfferScore } from "./scores";

export type OfferComparisonStatus =
  "none" | "comparing" | "ready" | "outdated" | "failed";

export const ANSWER_LEVELS = ["often", "some", "never"] as const;
export type AnswerLevel = (typeof ANSWER_LEVELS)[number];

/** La partie du CV où une demande a été trouvée. */
export const DEMAND_SOURCES = [
  "experience",
  "education",
  "project",
  "volunteering",
  "languages",
  "interests",
  "skills",
  "summary",
] as const;
export type DemandSource = (typeof DEMAND_SOURCES)[number];

/** UC-068 : une demande de l'offre, trouvée dans le CV ou à préciser. */
export interface OfferDemand {
  label: string;
  /** `null` : pas dans le CV. */
  foundIn: DemandSource | null;
  /** L'entreprise ou l'école, vide pour les autres parties. */
  foundAt: string;
  question: string;
  /** La phrase ajoutée au CV après « Oui, souvent », puis après « Oui, un peu ». */
  statement: string;
  helpStatement: string;
}

export interface OfferAnswer {
  demand: string;
  level: AnswerLevel;
  /** L'entreprise choisie, vide : ailleurs. */
  place: string;
}

export interface OfferComparison {
  status: OfferComparisonStatus;
  demands: OfferDemand[];
  answers: OfferAnswer[];
  /** Les entreprises du CV, pour situer un oui. */
  places: string[];
  /** R8 : l'offre est loin du CV. */
  isFar: boolean;
  /** UC-094 : le score du CV global, réponses comprises ; `null` : à venir. */
  score: OfferScore | null;
}

/** Une réponse en cours de saisie ; `place` nul : pas encore choisi. */
export interface DraftAnswer {
  level: AnswerLevel;
  place: string | null;
}

export const COMPARISON_POLL_MS = 1500;

export const comparisonPollingInterval = (
  comparison: Pick<OfferComparison, "status"> | undefined,
): number => (comparison?.status === "comparing" ? COMPARISON_POLL_MS : 0);

/** R10 : jamais comparée, ou l'offre ou le CV a changé depuis : elle se (re)lance. Un échec attend le candidat. */
export const shouldCompare = (
  comparison: Pick<OfferComparison, "status"> | undefined,
): boolean =>
  comparison?.status === "none" || comparison?.status === "outdated";

const answerTo = (comparison: OfferComparison, demand: OfferDemand) =>
  comparison.answers.find((answer) => answer.demand === demand.label);

export interface FoundDemand {
  label: string;
  source: DemandSource;
  place: string;
}

/** Déjà dans le CV : lu dedans, ou confirmé par une réponse. */
export const foundDemands = (comparison: OfferComparison): FoundDemand[] =>
  comparison.demands.flatMap((demand) => {
    if (demand.foundIn)
      return [
        { label: demand.label, source: demand.foundIn, place: demand.foundAt },
      ];
    const answer = answerTo(comparison, demand);
    if (!answer || answer.level === "never") return [];
    return [
      {
        label: demand.label,
        source: answer.place ? "experience" : "skills",
        place: answer.place,
      },
    ];
  });

/** Les demandes sans réponse. */
export const pendingDemands = (comparison: OfferComparison): OfferDemand[] =>
  comparison.demands.filter(
    (demand) => !demand.foundIn && !answerTo(comparison, demand),
  );

/** Les demandes auxquelles le candidat a répondu « jamais ». */
export const neverDemands = (comparison: OfferComparison): OfferDemand[] =>
  comparison.demands.filter(
    (demand) =>
      !demand.foundIn && answerTo(comparison, demand)?.level === "never",
  );

/** Ce que l'écran demande : ce qui n'a pas de réponse ; tout répondu, les « jamais » à revoir. */
export const questionsToAsk = (comparison: OfferComparison): OfferDemand[] => {
  const pending = pendingDemands(comparison);
  return pending.length > 0 ? pending : neverDemands(comparison);
};

/** R4 : la phrase que le CV dira, à montrer avant de confirmer. Vide pour « jamais ». */
export const statementFor = (
  demand: Pick<OfferDemand, "statement" | "helpStatement">,
  level: AnswerLevel,
): string =>
  level === "often"
    ? demand.statement
    : level === "some"
      ? demand.helpStatement
      : "";

/** Un oui dit aussi où ; « jamais » suffit seul. */
export const isAnswerComplete = (answer: DraftAnswer | undefined): boolean =>
  answer !== undefined && (answer.level === "never" || answer.place !== null);
