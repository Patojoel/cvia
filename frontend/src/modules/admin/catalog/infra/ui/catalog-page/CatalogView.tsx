import { ChevronRightIcon, GlobeIcon, UploadIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { ListGroup, listRowClassName } from "@/components/ui/list-group";
import { Modal } from "@/components/ui/modal";
import { Pill } from "@/components/ui/pill";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { adminPaths } from "../../../../routes/adminRoutes";
import { totalSources } from "../../../models/JobCatalog";
import { useAmounts } from "../../../../components/useAmounts";
import { StatCard } from "../../../../components/StatCard";
import { CatalogLinks } from "./components/CatalogLinks";
import { FreeBudgetCard } from "./components/FreeBudgetCard";
import { ImportSourcesForm } from "./components/ImportSourcesForm";
import { TodoList } from "./components/TodoList";
import { useCatalogPage, type CatalogPageBehavior } from "./useCatalogPage";

/** UC-119 : les pays dont on prépare les sites d'offres. */
export function CatalogView() {
  const { formatMessage, formatNumber } = useI18n();
  const page = useCatalogPage();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      {page.isInitialLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.catalog" })} />
      ) : page.isError ? (
        <QueryError error={page.error} onRetry={page.retry} />
      ) : (
        <Busy busy={page.isRefetching} className="flex flex-col gap-3">
          <TodoList todo={page.todo} />
          <dl className="grid grid-cols-2 gap-3">
            <StatCard
              label={formatMessage({ id: "admin.catalog.open" })}
              value={formatNumber(page.openPostings)}
            />
            <StatCard
              label={formatMessage({ id: "admin.catalog.new" })}
              value={formatNumber(page.newPostings)}
            />
          </dl>
          {page.countries.length === 0 ? (
            <p className="surface p-3 text-sm">
              {formatMessage({ id: "admin.catalog.empty" })}
            </p>
          ) : (
            <ListGroup
              title={formatMessage({ id: "admin.catalog.countries" })}
              pagination={page.countryPages}
            >
              {page.countries.map((country) => (
                <CountryRow key={country.countryCode} country={country} />
              ))}
            </ListGroup>
          )}
          <CatalogLinks />
          <FreeBudgetCard budget={page.apify} />
        </Busy>
      )}

      {!page.isInitialLoading && !page.isError && (
        <AppShellActionBar>
          <Button
            size="lg"
            className="w-full md:w-auto"
            onClick={page.openImport}
          >
            <UploadIcon aria-hidden="true" />
            {formatMessage({ id: "admin.catalog.import" })}
          </Button>
        </AppShellActionBar>
      )}

      <Modal
        open={page.isImporting}
        onClose={page.closeImport}
        title={formatMessage({ id: "admin.catalog.import" })}
      >
        <ImportSourcesForm />
      </Modal>
    </section>
  );
}

function CountryRow({
  country,
}: {
  country: CatalogPageBehavior["countries"][number];
}) {
  const { formatMessage } = useI18n();
  const { percent } = useAmounts();
  const { sources } = country;

  return (
    <li className="not-last:border-b">
      <Link
        to={adminPaths.countrySources(country.countryCode)}
        className={listRowClassName}
      >
        <GlobeIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-tile-teal"
        />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="text-sm font-medium wrap-anywhere">
            {country.name}
          </span>
          <span className="text-xs text-muted-foreground">
            {formatMessage({
              id: "admin.catalog.activeSites",
              values: { active: sources.active, total: totalSources(sources) },
            })}
          </span>
          {country.openPostings > 0 && (
            <span className="text-xs text-muted-foreground">
              {formatMessage({
                id: "admin.catalog.countryPostings",
                values: {
                  open: country.openPostings,
                  fresh: country.newPostings,
                },
              })}
              {country.undatedShare
                ? ` ${formatMessage({
                    id: "admin.catalog.undated",
                    values: { share: percent(country.undatedShare) },
                  })}`
                : ""}
            </span>
          )}
          {sources.broken > 0 && (
            <span className="text-xs font-medium text-destructive">
              {formatMessage({
                id: "admin.catalog.brokenSites",
                values: { count: sources.broken },
              })}
            </span>
          )}
        </span>
        <Pill tone={country.readySince ? "success" : "warning"}>
          {formatMessage({
            id: country.readySince
              ? "admin.catalog.ready"
              : "admin.catalog.preparing",
          })}
        </Pill>
        <ChevronRightIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-muted-foreground"
        />
      </Link>
    </li>
  );
}
