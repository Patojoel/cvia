import { ExternalLinkIcon, FilePenLineIcon } from "lucide-react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { AlertsPageBehavior } from "../useAlertsPage";
import { useOpenAlertOffer } from "./useOpenAlertOffer";

/** « Nouvelles offres ». Les textes viennent d'Internet : du texte seulement. */
export function AlertOffers({ page }: { page: AlertsPageBehavior }) {
  const { formatMessage } = useI18n();
  const opener = useOpenAlertOffer();

  return (
    <section aria-labelledby="alert-offers" className="flex flex-col gap-3">
      <h2 id="alert-offers" className="px-1 text-base font-semibold">
        {formatMessage({ id: "alerts.offers.heading" })}
      </h2>
      {opener.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{opener.errorMessage}</AlertDescription>
        </Alert>
      )}
      {page.offers.length === 0 ? (
        <p className="surface p-3 text-sm">
          {formatMessage({ id: "alerts.offers.none" })}
        </p>
      ) : (
        <ul className="grid grid-cols-1 gap-3 md:grid-cols-2">
          {page.offers.map(({ offer, employer, published }) => (
            <li
              key={offer.id}
              className={cn(
                "surface flex min-w-0 flex-col gap-1 p-3 wrap-anywhere",
                offer.isOpened && "text-muted-foreground",
              )}
            >
              <h3 className="text-base leading-tight font-semibold">
                {offer.title}
              </h3>
              {employer && <p className="text-[0.8125rem]">{employer}</p>}
              <p className="text-sm font-medium">
                {formatMessage({ id: `alerts.levels.${offer.level}` })}
              </p>
              {offer.isOpened && (
                <p className="text-[0.8125rem]">
                  {formatMessage({ id: "jobSearches.results.opened" })}
                </p>
              )}
              <p className="flex flex-wrap justify-between gap-x-3 text-[0.8125rem] text-muted-foreground">
                <span>{published}</span>
                <span>{offer.source}</span>
              </p>
              <div className="mt-auto flex flex-col gap-1 pt-2">
                <Button
                  variant={offer.isOpened ? "outline" : "secondary"}
                  disabled={opener.openingId !== null}
                  pendingLabel={
                    opener.openingId === offer.id &&
                    formatMessage({ id: "loading.foundOffer" })
                  }
                  onClick={() => opener.open(offer.id)}
                >
                  <FilePenLineIcon aria-hidden="true" />
                  {formatMessage({ id: "alerts.offers.tailor" })}
                </Button>
                {offer.url && (
                  <a
                    href={offer.url}
                    target="_blank"
                    rel="noopener noreferrer"
                    className={buttonVariants({
                      variant: "ghost",
                      className: "min-h-11 text-primary",
                    })}
                  >
                    <ExternalLinkIcon aria-hidden="true" />
                    {formatMessage({ id: "jobSearches.seeAd" })}
                  </a>
                )}
              </div>
            </li>
          ))}
        </ul>
      )}
      {page.hiddenCount > 0 && (
        <Button variant="ghost" className="text-primary" onClick={page.showAll}>
          {formatMessage({
            id: "jobSearches.results.more",
            values: { count: page.hiddenCount },
          })}
        </Button>
      )}
    </section>
  );
}
