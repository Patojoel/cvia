import { useParams } from "react-router-dom";

import { PageLoader, TaskLoader } from "@/components/feedback/Loaders";
import { AppShellHeaderTitle } from "@/components/app-shell";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { FoundOffers } from "./components/FoundOffers";
import { NoOffer } from "./components/NoOffer";
import { useSearchPage } from "./useSearchPage";

/** UC-096 : une recherche, de l'attente au résultat. */
export function SearchPageView() {
  const { searchId } = useParams();
  // Une autre recherche repart d'un écran neuf (groupes repliés, demandes).
  return <Search key={searchId} />;
}

function Search() {
  const { formatMessage } = useI18n();
  const page = useSearchPage();

  if (page.isInitialLoading)
    return <PageLoader label={formatMessage({ id: "loading.jobSearch" })} />;

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  if (page.phase === "searching")
    return (
      <TaskLoader
        mood="walk"
        label={formatMessage({
          id: "jobSearches.searching.title",
          values: page.names,
        })}
        hint={formatMessage({ id: "jobSearches.searching.body" })}
      />
    );

  if (page.phase === "ready")
    return (
      <section className="flex flex-1 flex-col gap-3">
        <AppShellHeaderTitle>
          {formatMessage({ id: "jobSearches.results.title" })}
        </AppShellHeaderTitle>
        <FoundOffers page={page} />
      </section>
    );

  return <NoOffer page={page} />;
}
