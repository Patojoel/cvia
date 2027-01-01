import { AppShellHeaderTitle } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
import { ListGroup } from "@/components/ui/list-group";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { SourceRow } from "./components/SourceRow";
import { useSourcesPage, type SourcesPageBehavior } from "./useSourcesPage";

/** UC-119 : les sites d'un pays et l'étape de chacun. */
export function SourcesView() {
  const { formatMessage } = useI18n();
  const page = useSourcesPage();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      <AppShellHeaderTitle>
        {page.countryName || formatMessage({ id: "admin.catalog.sites" })}
      </AppShellHeaderTitle>
      <StepFilters page={page} />

      {page.isInitialLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.sources" })} />
      ) : page.isError ? (
        <QueryError error={page.error} onRetry={page.retry} />
      ) : page.isEmpty ? (
        <p className="surface p-3 text-sm">
          {formatMessage({
            id: page.step
              ? "admin.catalog.sources.noneInStep"
              : "admin.catalog.sources.none",
          })}
        </p>
      ) : (
        <Busy busy={page.isRefetching} className="flex flex-col gap-3">
          <ListGroup>
            {page.sources.map((source) => (
              <SourceRow
                key={source.id}
                source={source}
                countryCode={page.countryCode}
              />
            ))}
          </ListGroup>
          {page.hasMore && (
            <Button
              variant="outline"
              pendingLabel={
                page.isLoadingMore &&
                formatMessage({ id: "admin.loading.sources" })
              }
              onClick={page.loadMore}
            >
              {formatMessage({ id: "admin.catalog.sources.more" })}
            </Button>
          )}
        </Busy>
      )}
    </section>
  );
}

/** Les étapes et leur nombre ; la rangée défile sur un petit écran. */
function StepFilters({ page }: { page: SourcesPageBehavior }) {
  const { formatMessage } = useI18n();
  if (!page.filters) return null;

  return (
    <ChoiceGroup
      aria-label={formatMessage({ id: "admin.catalog.sources.filter" })}
      value={page.step ?? "all"}
      onChange={page.filter}
      className="-mx-3 flex shrink-0 gap-1.5 overflow-x-auto px-3 py-1 [scrollbar-width:none] md:mx-0 md:flex-wrap md:px-0"
    >
      {page.filters.map(({ value, count }) => (
        <Choice
          key={value}
          value={value}
          className="min-h-11 shrink-0 rounded-full bg-card px-3.5 text-sm font-semibold whitespace-nowrap tabular-nums outline-none focus-visible:ring-3 focus-visible:ring-ring/50 data-pressed:bg-primary data-pressed:text-primary-foreground"
        >
          {formatMessage({
            id: `admin.catalog.stepCount.${value}`,
            values: { count },
          })}
        </Choice>
      ))}
    </ChoiceGroup>
  );
}
