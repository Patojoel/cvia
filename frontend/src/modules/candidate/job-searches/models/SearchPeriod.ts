import { addDays, clampDay, type DayBounds } from "@/shared/utils/calendar";

/** UC-112 R6 : quand les annonces ont été publiées. */
export type SearchPeriod =
  | { kind: "today" }
  | { kind: "week" }
  /** Les 30 derniers jours : le défaut. */
  | { kind: "month" }
  | { kind: "custom"; from: string; to: string };

export const PERIOD_KINDS = ["today", "week", "month", "custom"] as const;
export const DEFAULT_PERIOD: SearchPeriod = { kind: "month" };

/** Comme l'API : on remonte à 60 jours au plus. */
const MAX_PERIOD_DAYS = 60;

export const boundsFor = (today: string): DayBounds => ({
  min: addDays(today, -MAX_PERIOD_DAYS),
  max: today,
});

/** UC-121 R4 : aussi loin qu'on peut remonter. */
export const longestPeriod = (today: string): SearchPeriod => {
  const { min, max } = boundsFor(today);
  return { kind: "custom", from: min, to: max };
};

export interface PeriodDates {
  from: string | null;
  to: string | null;
}

/** Ce qui part à l'API : les deux dates, ou aucune pour les 30 derniers jours. */
export function periodDates(period: SearchPeriod, today: string): PeriodDates {
  switch (period.kind) {
    case "today":
      return { from: today, to: today };
    case "week":
      return { from: addDays(today, -6), to: today };
    case "month":
      return { from: null, to: null };
    case "custom": {
      const bounds = boundsFor(today);
      return {
        from: clampDay(period.from, bounds),
        to: clampDay(period.to, bounds),
      };
    }
  }
}
