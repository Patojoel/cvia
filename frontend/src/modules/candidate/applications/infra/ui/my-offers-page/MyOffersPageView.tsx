import { SearchIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellHeaderAction, AppShellHero } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { PageLoader } from "@/components/feedback/Loaders";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { FiltersSheet } from "./components/FiltersSheet";
import { NoOffer } from "./components/NoOffer";
import { OfferDetailPanel, OfferDetailSheet } from "./components/OfferDetail";
import { OfferList } from "./components/OfferList";
import { RemoveOfferSheet } from "./components/RemoveOfferSheet";
import { StepPills } from "./components/StepPills";
import { useMyOffersPage } from "./useMyOffersPage";

/** UC-113 : « Mes offres », de l'annonce à la réponse. */
export function MyOffersPageView() {
  const { formatMessage } = useI18n();
  const page = useMyOffersPage();

  if (page.isLoading)
    return <PageLoader label={formatMessage({ id: "loading.myOffers" })} />;
  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  if (page.isEmpty) return <NoOffer page={page} />;

  return (
    <Busy busy={page.isBusy} className="flex flex-col gap-3 md:gap-4">
      <AppShellHeaderAction>
        <Link
          to={page.searchHref}
          className={buttonVariants({ className: "max-md:hidden" })}
        >
          <SearchIcon aria-hidden="true" />
          {formatMessage({ id: "myOffers.newSearch" })}
        </Link>
      </AppShellHeaderAction>
      {/* Un message d'erreur ne doit pas passer sous le bleu. */}
      <AppShellHero overlap={!page.errorMessage}>
        <StepPills filters={page.filters} />
      </AppShellHero>

      {page.errorMessage && (
        <Alert variant="destructive" className="relative">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}

      <div className="relative grid grid-cols-1 items-start gap-4 lg:grid-cols-[minmax(0,1fr)_18rem] xl:grid-cols-[minmax(0,1fr)_23rem]">
        <OfferList page={page} />
        {page.isWide && page.selected && (
          <OfferDetailPanel page={page} row={page.selected} />
        )}
      </div>

      {!page.isWide && <OfferDetailSheet page={page} />}
      <FiltersSheet filters={page.filters} />
      <RemoveOfferSheet removal={page.removal} />
    </Busy>
  );
}
