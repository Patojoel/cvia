import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { calendarDaysBetween } from "../../../models/Application";

/** « Sotrac, envoyée hier » : l'entreprise si elle est connue, puis le jour de l'envoi. */
export function useSentLine() {
  const { formatDate, formatMessage } = useI18n();

  return (company: string, sentAt: string, now: Date): string => {
    const days = calendarDaysBetween(new Date(sentAt), now);
    const sent =
      days <= 0
        ? formatMessage({ id: "applications.sentToday" })
        : days === 1
          ? formatMessage({ id: "applications.sentYesterday" })
          : formatMessage({
              id: "applications.sentOn",
              values: {
                date: formatDate(sentAt, { day: "numeric", month: "long" }),
              },
            });
    return company
      ? `${company}, ${sent}`
      : `${sent[0]?.toUpperCase()}${sent.slice(1)}`;
  };
}
