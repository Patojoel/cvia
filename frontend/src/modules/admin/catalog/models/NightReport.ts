import type { ReadingProblem } from "./SourceTrial";

/** UC-122 R6 : ce qui demande un geste, dans l'ordre du serveur. */
export const TODO_KINDS = [
  "source_broken",
  "source_discarded",
  "country_below",
  "ai_cap_reached",
  "apify_low",
  "no_reading",
] as const;
export type TodoKind = (typeof TODO_KINDS)[number];

export interface Todo {
  kind: TodoKind;
  countryCode: string | null;
  sourceId: string | null;
  sourceName: string | null;
  problem: ReadingProblem | null;
  lastReadOn: string | null;
}

/** Une lecture ratée la nuit dernière : pas forcément à traiter, la suivante réessaie. */
export interface NightFailure {
  sourceId: string;
  name: string;
  countryCode: string;
  problem: ReadingProblem;
  failedNights: number;
  lastReadOn: string | null;
}

export interface NightReport {
  night: string;
  startedAt: string;
  /** Vide : elle tourne encore. */
  endedAt: string | null;
  sourcesRead: number;
  sourcesPlanned: number;
  added: number;
  updated: number;
  removed: number;
  duplicates: number;
  money: number;
  waiting: number;
  aiReadings: number;
  maxAiReadings: number;
  aiCostUsdMicros: number | null;
  failures: NightFailure[];
}

/** Les nombres de la nuit, dans l'ordre où ils se lisent ; un zéro sans intérêt se tait. */
export const NIGHT_COUNTS = [
  "added",
  "updated",
  "duplicates",
  "removed",
  "money",
  "waiting",
] as const satisfies readonly (keyof NightReport)[];

export const nightCounts = (night: NightReport) =>
  NIGHT_COUNTS.filter((kind) => kind === "added" || night[kind] > 0).map(
    (kind) => ({ kind, count: night[kind] }),
  );
