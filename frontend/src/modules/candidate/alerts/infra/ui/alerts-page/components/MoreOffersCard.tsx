import { SearchIcon } from "lucide-react";

import { ActionError } from "@/components/feedback/ActionError";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";

import type { AlertsPageBehavior } from "../useAlertsPage";
import { useObtainAlertOffers } from "./useObtainAlertOffers";

/** UC-121 A3 : « 6 autres offres vous attendent », avec leur prix. */
export function MoreOffersCard({
  more,
}: {
  more: AlertsPageBehavior["others"][number];
}) {
  const { formatMessage, formatNumber } = useI18n();
  const purchase = useObtainAlertOffers(more.alertId, more.offers);

  return (
    <li className="surface flex flex-col gap-3 p-3 md:p-4">
      <div className="flex items-center gap-3">
        <strong className="text-[2.75rem] leading-none font-bold tracking-tight text-primary tabular-nums">
          {formatNumber(more.waiting)}
        </strong>
        <div className="flex min-w-0 flex-1 flex-col gap-0.5">
          <h3 className="text-base leading-tight font-semibold">
            {formatMessage({
              id: "alerts.others.title",
              values: { count: more.waiting },
            })}
          </h3>
          <p className="text-sm text-muted-foreground wrap-anywhere">
            {more.from}
          </p>
        </div>
      </div>
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "alerts.others.help" })}
      </p>
      <ActionError message={purchase.errorMessage} onRetry={purchase.retry} />
      {more.missing > 0 ? (
        <>
          <p className="text-sm">
            {formatMessage({
              id: "jobSearches.form.missing",
              values: { count: more.missing },
            })}
          </p>
          <TopUpAction className="w-full md:w-auto md:self-start" />
        </>
      ) : (
        <Button
          size="lg"
          variant="secondary"
          className="w-full md:w-auto md:self-start md:px-8"
          pendingLabel={
            purchase.isSending && formatMessage({ id: "loading.readyOffers" })
          }
          onClick={purchase.obtain}
        >
          <SearchIcon aria-hidden="true" />
          {formatMessage({
            id: more.takesAll
              ? "jobSearches.form.seeAll"
              : "jobSearches.form.seeSome",
            values: { count: more.offers },
          })}
          <CreditPrice cost={more.credits} />
        </Button>
      )}
    </li>
  );
}
