import { Progress } from "@/components/ui/progress";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import {
  remainingPercent,
  type FreeBudget,
} from "../../../../models/JobCatalog";

/** Sous 1 $, il n'y a bientôt plus de recherche hors de notre base (UC-122 R6). */
const LOW_USD = 1;

/** UC-122 R3 : ce qu'il reste de l'offre gratuite d'Apify, et jusqu'à quand. */
export function FreeBudgetCard({ budget }: { budget: FreeBudget | null }) {
  const { formatMessage, formatNumber, formatDate } = useI18n();
  const title = formatMessage({ id: "admin.catalog.budget.title" });
  const usd = (amount: number) =>
    formatNumber(amount, {
      style: "currency",
      currency: "USD",
      currencyDisplay: "narrowSymbol",
    });

  return (
    <section className="surface flex flex-col gap-2 p-3">
      <h2 className="text-base font-semibold">{title}</h2>
      {budget && (
        <Progress
          value={remainingPercent(budget)}
          aria-label={title}
          tone={budget.remainingUsd < LOW_USD ? "warning" : "primary"}
        />
      )}
      <p className="text-sm text-muted-foreground">
        {budget
          ? formatMessage({
              id: "admin.catalog.budget.left",
              values: {
                left: usd(budget.remainingUsd),
                limit: usd(budget.limitUsd),
                date: formatDate(budget.renewsAt, {
                  day: "numeric",
                  month: "long",
                }),
              },
            })
          : formatMessage({ id: "admin.catalog.budget.unknown" })}
      </p>
    </section>
  );
}
