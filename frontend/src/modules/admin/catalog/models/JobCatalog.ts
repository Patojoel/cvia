import type { NightReport, Todo } from "./NightReport";
import type { ReadingProblem } from "./SourceTrial";

/** UC-119 : où en est un site de notre liste (liste fermée du serveur). */
export const SOURCE_STEPS = [
  "to_check",
  "active",
  "stopped",
  "broken",
  "discarded",
] as const;

export type SourceStep = (typeof SOURCE_STEPS)[number];

export type SourceCounts = Record<SourceStep, number>;

/** UC-122 R2 : ce que donne la lecture d'un site. */
export interface SourceHealth {
  openPostings: number;
  /** Dernière lecture réussie ; vide si jamais. */
  lastReadOn: string | null;
  failedNights: number;
  problem: ReadingProblem | null;
}

export interface JobSource extends SourceHealth {
  id: string;
  name: string;
  category: string;
  siteUrl: string;
  listUrl: string | null;
  step: SourceStep;
  stepSince: string;
  reason: string | null;
}

export interface JobSourcesPage {
  sources: JobSource[];
  counts: SourceCounts;
  page: number;
  total: number;
}

export interface PreparedCountry {
  countryCode: string;
  /** Vide tant que le pays n'est pas prêt : on cherche alors ailleurs. */
  readySince: string | null;
  sources: SourceCounts;
  openPostings: number;
  newPostings: number;
  /** Part des annonces sans date, de 0 à 1 ; vide sans annonce. */
  undatedShare: number | null;
}

/** L'offre gratuite d'Apify : rien n'est jamais dépensé au-delà. */
export interface FreeBudget {
  limitUsd: number;
  remainingUsd: number;
  renewsAt: string;
}

export interface CatalogOverview {
  countries: PreparedCountry[];
  apify: FreeBudget | null;
  todo: Todo[];
  lastNight: NightReport | null;
}

export const totalSources = (counts: SourceCounts): number =>
  SOURCE_STEPS.reduce((total, step) => total + counts[step], 0);

/** Une étape ajoutée plus tard au serveur se range dans « à contrôler ». */
export const toSourceStep = (value: string): SourceStep =>
  (SOURCE_STEPS as readonly string[]).includes(value)
    ? (value as SourceStep)
    : "to_check";

/** Le filtre gardé dans l'adresse ; inconnu ou absent : tous les sites. */
export const readStepFilter = (value: string | null): SourceStep | null =>
  value !== null && (SOURCE_STEPS as readonly string[]).includes(value)
    ? (value as SourceStep)
    : null;

/** La part restante du budget, en pour cent ; jamais hors de 0 à 100. */
export const remainingPercent = ({
  limitUsd,
  remainingUsd,
}: FreeBudget): number =>
  limitUsd <= 0
    ? 0
    : Math.round(Math.min(1, Math.max(0, remainingUsd / limitUsd)) * 100);

/**
 * Le nom du site, tel que le navigateur l'ouvrirait : une adresse écrite avec
 * des lettres d'un autre alphabet s'affiche sous sa vraie forme (« xn-- »).
 */
export function siteHost(url: string): string {
  try {
    return new URL(url).host;
  } catch {
    return url;
  }
}
