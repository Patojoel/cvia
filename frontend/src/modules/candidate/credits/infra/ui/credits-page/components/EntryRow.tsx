import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { CreditEntry } from "../../../../models/MyCredits";

const DATE_FORMAT = { day: "numeric", month: "long", year: "numeric" } as const;

/** UC-021 R9 : date, nature, montant signé et, pour les crédits offerts, leur échéance. */
export function EntryRow({ entry }: { entry: CreditEntry }) {
  const { formatMessage, formatDate, formatNumber } = useI18n();
  const date = formatDate(entry.createdAt, DATE_FORMAT);
  const description = entry.expiresAt
    ? `${date}. ${formatMessage({
        id: "pages.credits.expiresOn",
        values: { date: formatDate(entry.expiresAt, DATE_FORMAT) },
      })}`
    : date;

  return (
    <li className="flex min-h-13 items-center gap-3 px-3 py-2 not-last:border-b">
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="text-[0.9375rem] font-medium">
          {formatMessage({ id: `pages.credits.kinds.${entry.kind}` })}
        </span>
        <span className="text-[0.8125rem] text-muted-foreground">
          {description}
        </span>
      </span>
      <Pill tone={entry.amount > 0 ? "success" : "neutral"}>
        {formatNumber(entry.amount, { signDisplay: "always" })}
      </Pill>
    </li>
  );
}
