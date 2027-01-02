import { Paged } from "@/components/ui/pagination";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useListPages } from "@/shared/hooks/usePaging";

import { useAmounts } from "../../../../../components/useAmounts";
import type { aiTotal, SearchMonth } from "../../../../models/SearchMonth";
import { ReportRows } from "./ReportRows";

const SEARCHES = ["ours", "oursThenElsewhere", "elsewhere", "empty"] as const;
const MICROS_PER_USD = 1_000_000;

/** UC-122 R3 à R5 : les recherches, l'argent et ce que les gens n'ont pas trouvé. */
export function MonthReport({
  report,
  ai,
}: {
  report: SearchMonth;
  ai: ReturnType<typeof aiTotal>;
}) {
  const { formatMessage, formatNumber } = useI18n();
  const { usd } = useAmounts();
  const cost = (micros: number | null) =>
    micros === null
      ? formatMessage({ id: "admin.report.unknown" })
      : usd(micros);
  const unknownCalls = (count: number) =>
    count > 0
      ? formatMessage({ id: "admin.report.unknownCalls", values: { count } })
      : undefined;

  return (
    <>
      <ReportRows
        title={formatMessage({
          id: "admin.report.searches",
          values: { count: report.searches.total },
        })}
        rows={
          report.searches.total === 0
            ? []
            : SEARCHES.map((kind) => ({
                label: formatMessage({ id: `admin.report.searches.${kind}` }),
                value: formatNumber(report.searches[kind]),
              }))
        }
      />
      <ReportRows
        title={formatMessage({ id: "admin.report.credits" })}
        rows={(["purchased", "offered"] as const).map((kind) => ({
          label: formatMessage({ id: `admin.report.credits.${kind}` }),
          value: formatNumber(report.credits[kind]),
          help: formatMessage({ id: `admin.report.credits.${kind}.help` }),
        }))}
      />
      <ReportRows
        title={formatMessage({ id: "admin.report.costs" })}
        rows={[
          ...report.ai.map((line) => ({
            label: formatMessage({ id: `admin.report.ai.${line.usage}` }),
            value: cost(line.costUsdMicros),
            help: unknownCalls(line.unknownCalls),
          })),
          {
            label: formatMessage({ id: "admin.report.ai.total" }),
            value: cost(ai.costUsdMicros),
          },
          {
            label: formatMessage({ id: "admin.report.apify" }),
            value: report.apify
              ? usd(Math.round(report.apify.usedUsd * MICROS_PER_USD))
              : formatMessage({ id: "admin.report.unknown" }),
            help: formatMessage({
              id: report.apify
                ? "admin.report.apify.free"
                : "admin.report.apify.past",
            }),
          },
        ]}
      />
      {(report.searches.total > 0 || report.withoutResult.length > 0) && (
        <EmptySearches searches={report.withoutResult} />
      )}
    </>
  );
}

function EmptySearches({
  searches,
}: {
  searches: SearchMonth["withoutResult"];
}) {
  const { formatMessage } = useI18n();
  const countryName = useCountryName();
  const pages = useListPages(searches, { name: "empty" });
  const others = formatMessage({ id: "admin.report.others" });

  return (
    <section className="surface flex flex-col gap-2 p-3">
      <h2 className="text-base font-semibold">
        {formatMessage({ id: "admin.report.empty" })}
      </h2>
      <p className="text-xs text-muted-foreground">
        {formatMessage({
          id: searches.length
            ? "admin.report.empty.help"
            : "admin.report.empty.none",
        })}
      </p>
      {searches.length > 0 && (
        <Paged
          pagination={pages.pagination}
          barClassName="-mx-1 border-t pt-1.5"
        >
          <ul className="flex flex-col text-sm">
            {pages.items.map(({ countryCode, job, town, count }) => (
              <li
                key={JSON.stringify([countryCode, job, town])}
                className="flex items-baseline justify-between gap-3 border-b py-2 last:border-b-0 last:pb-0"
              >
                <span className="min-w-0 wrap-anywhere">
                  {job ?? others}
                  <span className="block text-xs text-muted-foreground">
                    {town ?? others}, {countryName(countryCode)}
                  </span>
                </span>
                <span className="shrink-0 font-semibold tabular-nums">
                  {formatMessage({
                    id: "admin.report.times",
                    values: { count },
                  })}
                </span>
              </li>
            ))}
          </ul>
        </Paged>
      )}
    </section>
  );
}
