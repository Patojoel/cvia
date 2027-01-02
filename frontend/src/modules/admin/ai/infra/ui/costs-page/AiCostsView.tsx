import { CoinsIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { Busy } from "@/components/feedback/Busy";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Field, FieldLabel } from "@/components/ui/field";
import { Paged } from "@/components/ui/pagination";
import { SelectOptions } from "@/components/ui/select";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { SegmentedChoice } from "../../../../components/SegmentedChoice";
import { StatCard } from "../../../../components/StatCard";
import { TargetNote } from "../../../../components/TargetNote";
import { useAmounts } from "../../../../components/useAmounts";
import { adminPaths } from "../../../../routes/adminRoutes";
import {
  COST_GROUPS,
  COST_PERIODS,
  COST_TO_REVENUE_TARGET,
  costShare,
  type AiCosts,
} from "../../../models/AiCosts";
import { knownCostMicros } from "../../../models/AiUsage";
import { useAiCostsPage, type AiCostsPageBehavior } from "./useAiCostsPage";

/** A07 : ce que coûte l'IA, face au revenu de la même période. */
export function AiCostsView() {
  const { formatMessage } = useI18n();
  const page = useAiCostsPage();

  return (
    <section className="mx-auto flex w-full max-w-4xl flex-1 flex-col gap-3">
      <SegmentedChoice
        label={formatMessage({ id: "admin.period.label" })}
        value={page.period}
        options={COST_PERIODS.map((value) => ({
          value,
          label: formatMessage({ id: `admin.period.${value}` }),
        }))}
        onChange={page.setPeriod}
      />
      <Field>
        <FieldLabel htmlFor="costs-group">
          {formatMessage({ id: "admin.costs.groupBy" })}
        </FieldLabel>
        <SelectOptions
          id="costs-group"
          value={page.groupBy}
          onChange={page.chooseGroup}
          options={COST_GROUPS.map((group) => ({
            value: group,
            label: formatMessage({ id: `admin.costs.group.${group}` }),
          }))}
        />
      </Field>

      {page.isLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.costs" })} />
      ) : page.isError ? (
        <QueryError error={page.error} onRetry={page.retry} />
      ) : page.isEmpty ? (
        <div className="flex flex-col items-center gap-2 p-4 text-center">
          <CoinsIcon
            aria-hidden="true"
            className="size-10 text-muted-foreground"
          />
          <p>{formatMessage({ id: "admin.costs.empty" })}</p>
        </div>
      ) : page.costs ? (
        <Busy busy={page.isRefetching} className="flex flex-col gap-3">
          <Totals costs={page.costs} issue={page.ratioIssue} />
          <UnknownCosts count={page.costs.totals.unknownCostCalls} />
          <Lines costs={page.costs} page={page} />
          <p className="px-1 text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "admin.costs.rule" })}
          </p>
        </Busy>
      ) : null}
    </section>
  );
}

function Totals({
  costs,
  issue,
}: {
  costs: AiCosts;
  issue: AiCostsPageBehavior["ratioIssue"];
}) {
  const { formatMessage, formatNumber } = useI18n();
  const { usd, money, percent } = useAmounts();
  const { totals, revenue } = costs;
  const cost = knownCostMicros(totals);
  const ratio = issue ? null : costs.costToRevenueRatio;

  return (
    <dl className="grid grid-cols-2 gap-3 md:grid-cols-3">
      <StatCard
        label={formatMessage({ id: "admin.costs.total" })}
        value={
          cost !== null
            ? usd(cost)
            : totals.calls === 0
              ? usd(0)
              : formatMessage({ id: "admin.costs.unknown" })
        }
        muted={cost === null && totals.calls > 0}
      >
        {formatMessage({
          id: "admin.costs.calls",
          values: { count: totals.calls, number: formatNumber(totals.calls) },
        })}
      </StatCard>
      <StatCard
        label={formatMessage({ id: "admin.costs.revenue" })}
        value={
          revenue.map((r) => money(r.amountMinor, r.currency)).join(" + ") ||
          formatMessage({ id: "admin.costs.noRevenue" })
        }
        muted={revenue.length === 0}
      >
        {formatMessage({ id: "admin.costs.revenueHelp" })}
      </StatCard>
      <StatCard
        className="max-md:col-span-2"
        label={formatMessage({ id: "admin.costs.ratio" })}
        value={
          ratio === null
            ? formatMessage({ id: "admin.costs.notComputed" })
            : percent(ratio)
        }
        muted={ratio === null}
      >
        {issue && formatMessage({ id: `admin.costs.issue.${issue}` })}
        {issue === "noRate" && (
          <Link
            to={adminPaths.country}
            className="inline-flex min-h-11 items-center text-sm font-medium text-primary"
          >
            {formatMessage({ id: "admin.costs.setRate" })}
          </Link>
        )}
        <TargetNote
          text={formatMessage({
            id: "admin.target.below",
            values: { target: percent(COST_TO_REVENUE_TARGET) },
          })}
          reached={ratio === null ? null : ratio < COST_TO_REVENUE_TARGET}
        />
      </StatCard>
    </dl>
  );
}

/** R3 : comptés à part, jamais comme 0. */
function UnknownCosts({ count }: { count: number }) {
  const { formatMessage, formatNumber } = useI18n();
  if (count === 0) return null;
  return (
    <Alert>
      <AlertDescription>
        {formatMessage({
          id: "admin.costs.unknownCalls",
          values: { count, number: formatNumber(count) },
        })}
      </AlertDescription>
    </Alert>
  );
}

function Lines({ costs, page }: { costs: AiCosts; page: AiCostsPageBehavior }) {
  const { formatMessage } = useI18n();
  const { usd, percent } = useAmounts();
  if (page.lines.length === 0) return null;

  return (
    <section className="flex flex-col gap-2">
      <h2 className="px-1 text-base font-semibold">
        {formatMessage({ id: "admin.costs.lines" })}
      </h2>
      <Paged
        pagination={page.linePages}
        className="surface"
        barClassName="border-t px-2 py-1.5"
      >
        <ul>
          {page.lines.map((line) => {
            const cost = knownCostMicros(line);
            const share = costShare(line, costs.totals);
            return (
              <li
                key={line.key ?? ""}
                className="flex flex-col gap-1.5 px-3 py-2.5 not-last:border-b"
              >
                <span className="flex items-baseline justify-between gap-3">
                  <span className="min-w-0 text-sm font-medium break-words">
                    {page.nameOf(line)}
                  </span>
                  <span className="shrink-0 text-sm font-semibold tabular-nums">
                    {cost === null
                      ? formatMessage({ id: "admin.costs.unknown" })
                      : usd(cost)}
                  </span>
                </span>
                {/* La part du coût : une seule couleur, le chiffre à côté. */}
                {cost !== null && (
                  <span className="flex items-center gap-2">
                    <span
                      aria-hidden="true"
                      className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"
                    >
                      <span
                        className="block h-full rounded-full bg-primary"
                        style={{ width: `${share * 100}%` }}
                      />
                    </span>
                    <span className="w-11 shrink-0 text-right text-xs text-muted-foreground tabular-nums">
                      <span className="sr-only">
                        {formatMessage({ id: "admin.costs.share" })}
                      </span>
                      {percent(share)}
                    </span>
                  </span>
                )}
                <span className="text-xs text-muted-foreground">
                  {page.detailOf(line)}
                </span>
              </li>
            );
          })}
        </ul>
      </Paged>
    </section>
  );
}
