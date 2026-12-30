import { SlidersHorizontalIcon } from "lucide-react";
import { useRef } from "react";

import { Button } from "@/components/ui/button";
import { Pagination } from "@/components/ui/pagination";
import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { MyOffersPageBehavior } from "../useMyOffersPage";
import type { OfferRow } from "../useOfferRows";
import { OfferActionButton } from "./OfferActionButton";

const columns =
  "lg:grid lg:grid-cols-[minmax(0,1fr)_4.5rem_minmax(0,10rem)] lg:gap-3 xl:grid-cols-[minmax(0,1fr)_6rem_minmax(0,13rem)]";

/** La carte du tableau : filtres, colonnes, puis une ligne par offre. */
export function OfferList({ page }: { page: MyOffersPageBehavior }) {
  const { formatMessage } = useI18n();
  const { filters, paging } = page;
  const top = useRef<HTMLElement>(null);

  return (
    <section ref={top} className="surface min-w-0 scroll-mt-20 overflow-hidden">
      <div className="flex flex-wrap items-center gap-x-2 gap-y-1 border-b py-1.5 pr-2 pl-3.5">
        <p
          aria-live="polite"
          className="mr-auto text-sm font-medium text-muted-foreground"
        >
          {formatMessage({
            id: "myOffers.count",
            values: { count: paging.slice.total },
          })}
        </p>
        {filters.hasAny && page.rows.length > 0 && (
          <Button
            variant="ghost"
            className="px-2 text-primary"
            onClick={filters.clear}
          >
            {formatMessage({ id: "myOffers.filters.clear" })}
          </Button>
        )}
        <Button variant="secondary" onClick={filters.sheet.open}>
          <SlidersHorizontalIcon aria-hidden="true" />
          {filters.activeCount > 0
            ? formatMessage({
                id: "myOffers.filters.openActive",
                values: { count: filters.activeCount },
              })
            : formatMessage({ id: "myOffers.filters.open" })}
        </Button>
      </div>

      {page.rows.length === 0 ? (
        <div className="flex flex-col items-center gap-2 px-4 py-8 text-center">
          <h2 className="text-base font-semibold">
            {formatMessage({ id: "myOffers.filtered.title" })}
          </h2>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "myOffers.filtered.text" })}
          </p>
          <Button size="lg" onClick={filters.clear}>
            {formatMessage({ id: "myOffers.filters.clear" })}
          </Button>
        </div>
      ) : (
        <>
          <div
            aria-hidden="true"
            className={cn(
              columns,
              "border-b px-3.5 py-2.5 text-[0.8125rem] font-medium text-muted-foreground max-lg:hidden",
            )}
          >
            <span>{formatMessage({ id: "myOffers.column.offer" })}</span>
            <span>{formatMessage({ id: "myOffers.column.published" })}</span>
            <span>{formatMessage({ id: "myOffers.column.state" })}</span>
          </div>
          <ul>
            {page.rows.map((row) => (
              <Row key={row.id} page={page} row={row} />
            ))}
          </ul>
          <Pagination
            slice={paging.slice}
            size={paging.size}
            sizes={paging.sizes}
            onPage={(next) => {
              paging.goTo(next);
              // La page suivante se lit depuis son début.
              top.current?.scrollIntoView({ block: "start" });
            }}
            onSize={paging.resize}
            className={cn(
              "border-t px-2 py-1.5",
              paging.slice.pageCount === 1 && "max-md:hidden",
            )}
          />
        </>
      )}
    </section>
  );
}

/** Toucher la ligne ouvre le détail ; les textes viennent d'Internet, en texte seul. */
function Row({ page, row }: { page: MyOffersPageBehavior; row: OfferRow }) {
  const isSelected = page.isWide && page.selected?.id === row.id;

  return (
    <li
      className={cn(
        "relative flex items-center gap-3 px-3.5 py-3 not-last:border-b",
        columns,
        isSelected && "bg-secondary",
      )}
    >
      <span className="flex min-w-0 flex-1 flex-col wrap-anywhere">
        <button
          type="button"
          aria-current={isSelected || undefined}
          onClick={() => page.select(row.id)}
          className="text-left text-base leading-tight font-semibold outline-none after:absolute after:inset-0 focus-visible:after:ring-3 focus-visible:after:ring-ring/50 focus-visible:after:ring-inset"
        >
          <span className="line-clamp-2">{row.title}</span>
        </button>
        {row.employer && (
          <span className="line-clamp-2 text-sm text-muted-foreground">
            {row.employer}
          </span>
        )}
        <span className="text-sm font-semibold text-primary lg:hidden">
          {row.stateText}
        </span>
        {row.deadline?.isPressing && (
          <span className="text-sm font-semibold text-destructive">
            {row.deadline.text}
          </span>
        )}
      </span>
      <span className="text-sm tabular-nums max-lg:hidden">
        {row.published}
      </span>
      <span className="min-w-0 max-lg:hidden">
        <Pill
          tone={row.tone}
          className="max-w-full py-1.5 leading-tight whitespace-normal"
        >
          {row.pillText}
        </Pill>
      </span>
      <span className="relative shrink-0 lg:hidden">
        <OfferActionButton page={page} row={row} />
      </span>
    </li>
  );
}
