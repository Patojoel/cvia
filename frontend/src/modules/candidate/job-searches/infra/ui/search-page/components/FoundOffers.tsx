import { CheckIcon } from "lucide-react";

import { ActionError } from "@/components/feedback/ActionError";
import { AppShellHero } from "@/components/app-shell";
import { Button } from "@/components/ui/button";
import { Pill } from "@/components/ui/pill";
import { MascotFace } from "@/components/mascot";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { AlertEntryCard } from "@/modules/candidate/alerts/infra/ui/alert-entry/AlertEntryCard";

import type { SearchPageBehavior } from "../useSearchPage";
import { ElsewhereBlock } from "./ElsewhereBlock";
import { RankingBlock } from "./RankingBlock";
import { ShortOfferSheet } from "./ShortOfferSheet";

type Row = SearchPageBehavior["groups"][number]["offers"][number];

/** Le nombre sur le bleu, puis les offres : par date, et par proximité dès que le tri arrive. */
export function FoundOffers({ page }: { page: SearchPageBehavior }) {
  const { formatMessage, formatNumber } = useI18n();

  return (
    <>
      <AppShellHero>
        <p className="flex items-end gap-3">
          <span className="text-[5rem] leading-[0.8] font-bold tracking-tight text-highlight tabular-nums md:text-primary">
            {formatNumber(page.count)}
          </span>
          <span className="min-w-0 text-lg leading-tight font-semibold">
            {formatMessage({
              id: "jobSearches.results.summary",
              values: { ...page.names, count: page.count },
            })}
            {", "}
            {page.criteria}
          </span>
        </p>
      </AppShellHero>

      {page.partialRefund && (
        <p role="status" className="surface p-3 text-sm font-medium">
          {formatMessage({
            id: "jobSearches.results.partial",
            values: page.partialRefund,
          })}
        </p>
      )}
      {page.isReused && (
        <p role="status" className="surface p-3 text-sm">
          {formatMessage({ id: "jobSearches.results.reused" })}
        </p>
      )}
      {page.isUncompared && (
        <p className="px-1 text-sm text-muted-foreground">
          {formatMessage({ id: "jobSearches.results.uncompared" })}
        </p>
      )}
      <RankingBlock ranking={page.ranking} />
      <ActionError message={page.errorMessage} onRetry={page.retryOpening} />

      {page.groups.map((group) => (
        <section key={group.level} className="flex flex-col gap-3">
          <h2 className="px-1 text-[0.9375rem] font-semibold">
            {formatMessage({ id: `jobSearches.levels.${group.level}` })}{" "}
            <span className="font-medium text-muted-foreground">
              {formatNumber(group.count)}
            </span>
          </h2>
          <ul className="grid grid-cols-1 gap-3 md:grid-cols-2">
            {group.offers.map((row) => (
              <li key={row.offer.id} className="min-w-0">
                <OfferCard
                  row={row}
                  isBusy={page.opener.openingId !== null}
                  onOpen={() => page.opener.choose(row.offer)}
                />
              </li>
            ))}
          </ul>
          {group.hiddenCount > 0 && (
            <Button
              variant="ghost"
              className="text-primary"
              onClick={() => page.expand(group.level)}
            >
              {formatMessage({
                id: "jobSearches.results.more",
                values: { count: group.hiddenCount },
              })}
            </Button>
          )}
        </section>
      ))}

      <ElsewhereBlock elsewhere={page.elsewhere} />
      {page.alertSearch && <AlertEntryCard search={page.alertSearch} />}

      <ShortOfferSheet opener={page.opener} />
    </>
  );
}

/** Les textes viennent d'Internet : rendus comme du texte seulement. */
function OfferCard({
  row,
  isBusy,
  onOpen,
}: {
  row: Row;
  isBusy: boolean;
  onOpen: () => void;
}) {
  const { formatMessage } = useI18n();
  const { offer } = row;

  return (
    <button
      type="button"
      disabled={isBusy}
      aria-busy={row.isOpening || undefined}
      onClick={onOpen}
      className="surface flex h-full min-h-11 w-full flex-col gap-1 px-3.5 py-3 text-left wrap-anywhere outline-none focus-visible:ring-3 focus-visible:ring-ring/40"
    >
      <span className="text-base leading-tight font-semibold">
        {offer.title}
      </span>
      {(offer.isRemote || offer.isResidentsOnly) && (
        <span className="flex flex-wrap gap-1.5">
          {offer.isRemote && (
            <Pill tone="info">
              {formatMessage({ id: "jobSearches.results.remote" })}
            </Pill>
          )}
          {offer.isResidentsOnly && (
            <Pill
              tone="warning"
              className="max-w-full py-1.5 leading-tight whitespace-normal"
            >
              {formatMessage({ id: "jobSearches.results.residents" })}
            </Pill>
          )}
        </span>
      )}
      {row.employer && (
        <span className="text-[0.8125rem] text-muted-foreground">
          {row.employer}
        </span>
      )}
      {offer.reason && <span className="text-sm">{offer.reason}</span>}
      {offer.isShort && (
        <span className="text-[0.8125rem] font-medium text-warning">
          {formatMessage({ id: "jobSearches.results.short" })}
        </span>
      )}
      {offer.isOpened && (
        <span className="flex items-center gap-1 text-[0.8125rem] font-medium text-success">
          <CheckIcon className="size-4 shrink-0" aria-hidden="true" />
          {formatMessage({ id: "jobSearches.results.opened" })}
        </span>
      )}
      <span className="mt-auto pt-1 text-[0.8125rem] text-muted-foreground">
        {row.published}
      </span>
      {row.isOpening && (
        <span className="flex items-center gap-2 text-sm font-medium">
          <MascotFace />
          <span aria-live="polite">
            {formatMessage({ id: "loading.foundOffer" })}
          </span>
        </span>
      )}
    </button>
  );
}
