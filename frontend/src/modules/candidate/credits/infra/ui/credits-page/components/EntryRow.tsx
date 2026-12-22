import {
  CoinsIcon,
  GiftIcon,
  HourglassIcon,
  Undo2Icon,
  type LucideIcon,
} from "lucide-react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { CreditEntry } from "../../../../models/MyCredits";

const DATE_FORMAT = { day: "numeric", month: "long", year: "numeric" } as const;

const ICONS: Partial<Record<CreditEntry["kind"], LucideIcon>> = {
  welcome_bonus: GiftIcon,
  expiry: HourglassIcon,
  refund: Undo2Icon,
};

/** UC-021 R9 : date, nature, montant signé et, pour les crédits offerts, leur échéance. */
export function EntryRow({ entry }: { entry: CreditEntry }) {
  const { formatMessage, formatDate, formatNumber } = useI18n();
  const Icon = ICONS[entry.kind] ?? CoinsIcon;
  const date = formatDate(entry.createdAt, DATE_FORMAT);
  const description = entry.expiresAt
    ? `${date} · ${formatMessage({
        id: "pages.credits.expiresOn",
        values: { date: formatDate(entry.expiresAt, DATE_FORMAT) },
      })}`
    : date;

  return (
    <li className="flex min-h-14 items-center gap-3 px-4 py-3 not-last:border-b">
      <Icon
        aria-hidden="true"
        className="size-5 shrink-0 text-muted-foreground"
      />
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="text-sm font-medium">
          {formatMessage({ id: `pages.credits.kinds.${entry.kind}` })}
        </span>
        <span className="text-xs text-muted-foreground">{description}</span>
      </span>
      <span
        className={
          entry.amount > 0
            ? "shrink-0 text-sm font-semibold text-primary"
            : "shrink-0 text-sm font-semibold"
        }
      >
        {formatNumber(entry.amount, { signDisplay: "always" })}
      </span>
    </li>
  );
}
