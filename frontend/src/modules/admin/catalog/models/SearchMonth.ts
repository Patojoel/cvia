/** UC-122 R3 : à quoi l'IA a servi dans la recherche. */
export const AI_USAGES = [
  "reading",
  "trial",
  "classify",
  "search_ranking",
  "alert_ranking",
] as const;
export type AiUsageKind = (typeof AI_USAGES)[number];

export interface AiUsageLine {
  usage: AiUsageKind;
  calls: number;
  /** Vide : aucun coût connu, ce qui n'est pas zéro. */
  costUsdMicros: number | null;
  unknownCalls: number;
}

/** R5 : `null` veut dire « Autres », écrit par moins de trois comptes. */
export interface EmptySearch {
  countryCode: string;
  job: string | null;
  town: string | null;
  count: number;
}

export interface SearchMonth {
  month: string;
  searches: {
    total: number;
    ours: number;
    oursThenElsewhere: number;
    elsewhere: number;
    empty: number;
  };
  ai: AiUsageLine[];
  apify: { usedUsd: number; limitUsd: number } | null;
  credits: { purchased: number; offered: number };
  withoutResult: EmptySearch[];
}

const monthOf = (year: number, month: number) =>
  `${year}-${String(month + 1).padStart(2, "0")}`;

/** Ce mois et les précédents, du plus récent au plus ancien, à l'heure de l'appareil. */
export const lastMonths = (now: Date, count: number): string[] =>
  Array.from({ length: count }, (_, back) => {
    const day = new Date(now.getFullYear(), now.getMonth() - back, 1);
    return monthOf(day.getFullYear(), day.getMonth());
  });

/** Le mois gardé dans l'adresse ; un autre texte : le mois en cours. */
export const readMonth = (
  value: string | null,
  months: readonly string[],
): string => months.find((month) => month === value) ?? months[0]!;

/** Le premier jour du mois, pour l'écrire en toutes lettres. */
export const firstDay = (month: string): Date => {
  const [year, number] = month.split("-").map(Number);
  return new Date(year!, number! - 1, 1);
};

/** R3 : le total connu, et le nombre d'appels dont le coût ne l'est pas. */
export const aiTotal = (
  lines: readonly AiUsageLine[],
): { costUsdMicros: number | null; unknownCalls: number } => {
  const known = lines.filter((line) => line.costUsdMicros !== null);
  return {
    costUsdMicros:
      known.length || !lines.length
        ? known.reduce((total, line) => total + line.costUsdMicros!, 0)
        : null,
    unknownCalls: lines.reduce((total, line) => total + line.unknownCalls, 0),
  };
};
