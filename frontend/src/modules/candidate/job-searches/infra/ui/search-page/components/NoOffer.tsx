import { CheckIcon, SearchIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import { AppShellActionBar } from "@/components/app-shell";
import { Mascot } from "@/components/mascot";
import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { AlertEntryCard } from "@/modules/candidate/alerts/infra/ui/alert-entry/AlertEntryCard";

import type { SearchPageBehavior } from "../useSearchPage";

const WIDE = "w-full md:w-auto md:px-8";

/** Écran 12 : rien trouvé, ou le service en panne ; les crédits sont rendus, sauf recherche reprise. */
export function NoOffer({ page }: { page: SearchPageBehavior }) {
  const { formatMessage } = useI18n();
  const isNone = page.phase === "none";
  // Rien à la ville : tout le pays. Sinon un autre métier.
  const relaunch = isNone
    ? page.wholeCountry && {
        label: page.wholeCountry,
        run: page.searchWholeCountry,
      }
    : {
        label: formatMessage({ id: "common.retry" }),
        run: page.searchAgain,
      };

  return (
    <section className="flex flex-1 flex-col items-center justify-center gap-3 py-6 text-center">
      <Mascot mood="sorry" className="w-36" />
      <h2 className="text-xl leading-tight text-balance wrap-anywhere">
        {formatMessage({
          id: isNone ? "jobSearches.none.title" : "jobSearches.failed.title",
          values: page.names,
        })}
      </h2>
      {isNone && (
        <p className="max-w-sm text-sm">
          {formatMessage({ id: "jobSearches.none.body" })}
        </p>
      )}
      {page.isReused ? (
        // Rouverte sans débit : rien ne vient d'être rendu.
        <p className="text-sm">
          {formatMessage({ id: "jobSearches.reusedEmpty" })}
        </p>
      ) : (
        <p className="flex items-start gap-2 text-left font-semibold text-success">
          <CheckIcon className="mt-0.5 size-5 shrink-0" aria-hidden="true" />
          <span aria-live="polite">
            {formatMessage({
              id: "jobSearches.refunded",
              values: { cost: page.cost },
            })}
            {page.balance !== undefined && (
              <>
                {" "}
                {formatMessage({
                  id: "jobSearches.remaining",
                  values: { balance: page.balance },
                })}
              </>
            )}
          </span>
        </p>
      )}
      <ActionError message={page.errorMessage} />

      <div className="self-stretch">
        {page.alertSearch && <AlertEntryCard search={page.alertSearch} />}
      </div>

      <AppShellActionBar>
        <div className="flex w-full flex-col items-center gap-1 md:flex-row md:justify-end md:gap-3">
          {relaunch && (
            <Button
              size="lg"
              className={`${WIDE} md:order-2`}
              pendingLabel={
                page.sending && formatMessage({ id: "loading.jobSearchSend" })
              }
              onClick={relaunch.run}
            >
              <SearchIcon aria-hidden="true" />
              {relaunch.label}
              <CreditPrice cost={page.cost} />
            </Button>
          )}
          <Link
            to={page.changeJobHref}
            className={buttonVariants({
              size: "lg",
              variant: relaunch ? "ghost" : "default",
              className: relaunch ? `${WIDE} text-primary` : WIDE,
            })}
          >
            {formatMessage({ id: "jobSearches.changeJob" })}
          </Link>
        </div>
      </AppShellActionBar>
    </section>
  );
}
