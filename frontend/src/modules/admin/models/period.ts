/** Les périodes proposées par les écrans de chiffres (366 jours au plus côté API). */
export type StatPeriod = "7d" | "30d" | "month" | "12m";

const DAY_MS = 86_400_000;
const DAYS = { "7d": 7, "30d": 30, "12m": 365 } as const;

/** Du début de la période (« ce mois » : le 1er, heure locale) jusqu'à maintenant. */
export function periodRange(
  period: StatPeriod,
  now: Date,
): { from: string; to: string } {
  const from =
    period === "month"
      ? new Date(now.getFullYear(), now.getMonth(), 1)
      : new Date(now.getTime() - DAYS[period] * DAY_MS);
  return { from: from.toISOString(), to: now.toISOString() };
}
