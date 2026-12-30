import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useLanguage } from "@/lib/i18n/hooks/useLanguage";

/**
 * Deux jours écrits dans une phrase : « 28 décembre », « du 7 au 28 décembre ».
 * Sans tiret entre les dates (choix du user).
 */
export function usePeriodLabel() {
  const { formatMessage } = useI18n();
  const { locale } = useLanguage();

  return (from: string, to: string, month: "long" | "short" = "long") => {
    const day = (value: string, options: Intl.DateTimeFormatOptions) =>
      new Intl.DateTimeFormat(locale, { ...options, timeZone: "UTC" }).format(
        new Date(`${value}T00:00:00Z`),
      );
    const whole = { day: "numeric", month } as const;
    if (from === to) return { isOneDay: true, text: day(to, whole) };
    // En français, le mois ne se répète pas.
    const shortStart =
      locale.startsWith("fr") && from.slice(0, 7) === to.slice(0, 7);
    return {
      isOneDay: false,
      text: formatMessage({
        id: "jobSearches.period.range",
        values: {
          from: day(from, shortStart ? { day: "numeric" } : whole),
          to: day(to, whole),
        },
      }),
    };
  };
}
