import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { GiftCard } from "../components/GiftCard";
import { useOfferedCredits } from "./useOfferedCredits";

/** UC-021 R11 : « 5 crédits offerts pour commencer », leur usage et leur échéance. */
export function OfferedCreditsView({ note }: { note?: string }) {
  const { formatMessage, formatDate } = useI18n();
  const offered = useOfferedCredits();

  return offered ? (
    <GiftCard
      title={formatMessage({
        id: "credits.offered.title",
        values: { count: offered.count },
      })}
      body={formatMessage({
        id: "credits.offered.body",
        values: {
          count: offered.count,
          date: formatDate(offered.expiresAt, {
            day: "numeric",
            month: "long",
            year: "numeric",
          }),
        },
      })}
      note={note}
    />
  ) : null;
}
