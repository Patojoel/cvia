/**
 * UC-094, UC-095 : les scores calculés par l'API. Le front ne calcule aucun
 * nombre : il les range et dit ce qu'il y a à faire.
 */
import { CV_SECTIONS, type CvSection } from "./CvSections";
import type { DemandSource } from "./OfferComparison";

export const SCORE_STATUSES = [
  "none",
  "computing",
  "ready",
  "outdated",
  "failed",
] as const;
export type ScoreStatus = (typeof SCORE_STATUSES)[number];

export const DEMAND_LEVELS = [
  "proven",
  "reworded",
  "partial",
  "absent",
] as const;
export type DemandLevel = (typeof DEMAND_LEVELS)[number];

/** Ce qu'on dit d'une demande : « seulement cité » est un « en partie » sans exemple. */
export type DemandMark = DemandLevel | "listed";

export type ScorePartCode = "demands" | "experience" | "diploma";

export interface ScorePart<TCode extends string = ScorePartCode> {
  code: TCode;
  points: number;
  max: number;
}

export interface ScoreDemand {
  label: string;
  isEssential: boolean;
  level: DemandLevel;
  /** La ligne du CV qui la prouve, vide si absente. */
  proof: string;
  foundIn: DemandSource | null;
}

export interface OfferScore {
  value: number;
  parts: ScorePart[];
  demands: ScoreDemand[];
  experience: { askedYears: number; months: number } | null;
  diploma: {
    askedLevel: number;
    askedField: string;
    proof: string;
  } | null;
}

export interface TailoredCvScore {
  status: ScoreStatus;
  lastValue: number | null;
  before: OfferScore | null;
  after: OfferScore | null;
}

export const QUALITY_PARTS = [
  "contact",
  "title",
  "summary",
  "missions",
  "precision",
  "dates",
  "degree",
  "skills",
  "language",
] as const;
export type QualityPartCode = (typeof QUALITY_PARTS)[number] | "other";

export const WEAKNESS_CODES = [
  "CONTACT_MISSING",
  "TITLE_MISSING",
  "TITLE_VAGUE",
  "TITLE_MEANINGLESS",
  "SUMMARY_MISSING",
  "SUMMARY_GENERIC",
  "SUMMARY_MEANINGLESS",
  "NO_FIGURES",
  "FEW_FIGURES",
  "JOB_DATES_MISSING",
  "DEGREE_YEAR_MISSING",
  "DEGREE_MISSING",
  "SKILLS_MISSING",
  "SKILLS_PARTLY",
  "SKILLS_UNRELATED",
  "LANGUAGE_ERRORS",
  "NO_EXPERIENCE",
  "NO_MISSIONS",
  "LINE_VAGUE",
  "LINE_MEANINGLESS",
  "LINE_SPELLING",
  "LINE_DUPLICATE",
  "FEW_MISSIONS",
] as const;
export type WeaknessCode = (typeof WEAKNESS_CODES)[number] | "other";

export interface CvWeakness {
  code: WeaknessCode;
  /** La section de l'éditeur ; `null` si ce front ne la connaît pas. */
  section: CvSection | null;
  /** La ligne en cause, ou vide. */
  text: string;
}

export interface GlobalCvScore {
  status: ScoreStatus;
  lastValue: number | null;
  value: number | null;
  parts: ScorePart<QualityPartCode>[];
  weaknesses: CvWeakness[];
}

export const SCORE_POLL_MS = 2000;
export const SCORE_DAILY_LIMIT_CODE = "CV_SCORE_DAILY_LIMIT";

export const scorePollingInterval = (
  status: ScoreStatus | undefined,
): number => (status === "computing" ? SCORE_POLL_MS : 0);

/** Jamais calculé, ou le CV a changé : le score se demande. Un échec attend le candidat. */
export const shouldRequestScore = (status: ScoreStatus | undefined): boolean =>
  status === "none" || status === "outdated";

export type ScorePhase = "computing" | "ready" | "unavailable" | "limit";

/** R9 : ce que l'écran montre, d'après le score lu et un éventuel refus. */
export const scorePhase = (state: {
  status: ScoreStatus | undefined;
  refusalCode: string | null | undefined;
  hasError: boolean;
}): ScorePhase => {
  if (state.status === "ready") return "ready";
  if (state.refusalCode === SCORE_DAILY_LIMIT_CODE) return "limit";
  if (state.refusalCode !== undefined && state.refusalCode !== null)
    return "unavailable";
  if (state.status === "failed" || (state.hasError && !state.status))
    return "unavailable";
  return "computing";
};

const LISTED_SOURCES: readonly (DemandSource | null)[] = ["skills", "summary"];

export const demandMark = (
  demand: Pick<ScoreDemand, "level" | "foundIn">,
): DemandMark =>
  demand.level === "partial" && LISTED_SOURCES.includes(demand.foundIn)
    ? "listed"
    : demand.level;

const MARK_RANK: Record<DemandMark, number> = {
  absent: 0,
  listed: 1,
  partial: 1,
  reworded: 2,
  proven: 3,
};

/** Une ligne du détail d'un score face à une offre. */
export type ScoreRow =
  | { kind: "demand"; key: string; mark: DemandMark; demand: ScoreDemand }
  | {
      kind: "experience";
      key: "experience";
      mark: DemandMark;
      askedYears: number;
      months: number;
    }
  | {
      kind: "diploma";
      key: "diploma";
      mark: DemandMark;
      askedLevel: number;
      askedField: string;
      proof: string;
    };

/** Le niveau de l'expérience et du diplôme se lit dans les points de leur partie. */
const partMark = (score: OfferScore, code: ScorePartCode): DemandMark => {
  const part = score.parts.find((item) => item.code === code);
  if (!part || part.points <= 0) return "absent";
  return part.points >= part.max ? "proven" : "partial";
};

/** Les demandes (essentielles d'abord), puis les années et le diplôme demandés. */
export const scoreRows = (score: OfferScore): ScoreRow[] => [
  ...[...score.demands]
    .sort((a, b) => Number(b.isEssential) - Number(a.isEssential))
    .map((demand): ScoreRow => ({
      kind: "demand",
      key: `demand:${demand.label}`,
      mark: demandMark(demand),
      demand,
    })),
  ...(score.experience
    ? [
        {
          kind: "experience",
          key: "experience",
          mark: partMark(score, "experience"),
          ...score.experience,
        } as const,
      ]
    : []),
  ...(score.diploma
    ? [
        {
          kind: "diploma",
          key: "diploma",
          mark: partMark(score, "diploma"),
          ...score.diploma,
        } as const,
      ]
    : []),
];

/** Sur l'offre : ce qui est à renforcer, et ce qui est déjà prouvé. */
export const offerReview = (score: OfferScore) => {
  const rows = scoreRows(score);
  return {
    // Une demande absente est déjà dans « à préciser » ; les années et le diplôme, non.
    toStrengthen: rows.filter(
      (row) =>
        row.mark !== "proven" &&
        (row.kind !== "demand" || row.mark !== "absent"),
    ),
    proven: rows.filter((row) => row.mark === "proven"),
  };
};

/** R7 : ce que l'adaptation a fait monter, et ce qui bloque encore. */
export const tailoringReview = (
  before: OfferScore | null,
  after: OfferScore | null,
) => {
  if (!after) return { gains: [], blockers: [] };
  const old = new Map(
    (before ? scoreRows(before) : []).map((row) => [row.key, row.mark]),
  );
  const rows = scoreRows(after);
  return {
    gains: rows.filter((row) => {
      const mark = old.get(row.key);
      return mark !== undefined && MARK_RANK[row.mark] > MARK_RANK[mark];
    }),
    blockers: rows.filter((row) => MARK_RANK[row.mark] <= MARK_RANK.partial),
  };
};

export const yearsAndMonths = (months: number) => ({
  years: Math.floor(months / 12),
  months: months % 12,
});

/** UC-095 : les parties qui coûtent le plus de points d'abord. */
export const sortedParts = <TPart extends { points: number; max: number }>(
  parts: readonly TPart[],
): TPart[] =>
  [...parts].sort(
    (a, b) => b.max - b.points - (a.max - a.points) || b.max - a.max,
  );

/** Les sections à ouvrir dans l'éditeur pour corriger, sans doublon. */
export const weakSections = (
  weaknesses: readonly CvWeakness[],
): CvSection[] => [
  ...new Set(weaknesses.flatMap(({ section }) => (section ? [section] : []))),
];

export const sectionOf = (value: string): CvSection | null =>
  CV_SECTIONS.find((section) => section === value) ?? null;
