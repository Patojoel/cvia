import { ChevronRightIcon, TriangleAlertIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { ListGroup, listRowClassName } from "@/components/ui/list-group";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useListPages } from "@/shared/hooks/usePaging";

import { useAmounts } from "../../../../../components/useAmounts";
import { adminPaths } from "../../../../../routes/adminRoutes";
import {
  nightCounts,
  type NightFailure,
  type NightReport,
} from "../../../../models/NightReport";
import { ReportRows } from "./ReportRows";

/** UC-122 R2 : la dernière nuit de lecture, puis les sites qu'elle n'a pas pu lire. */
export function NightCard({ night }: { night: NightReport | null }) {
  const { formatMessage, formatNumber, formatDate } = useI18n();
  const { usd } = useAmounts();
  if (!night)
    return (
      <p className="surface p-3 text-sm">
        {formatMessage({ id: "admin.report.noNight" })}
      </p>
    );

  const time = (at: string) => formatDate(at, { timeStyle: "short" });
  return (
    <>
      <ReportRows
        title={formatMessage({
          id: night.endedAt
            ? "admin.report.night"
            : "admin.report.nightRunning",
          values: {
            date: formatDate(night.startedAt, {
              day: "numeric",
              month: "long",
            }),
            from: time(night.startedAt),
            to: night.endedAt ? time(night.endedAt) : "",
          },
        })}
        rows={[
          {
            label: formatMessage({ id: "admin.report.sites" }),
            value: formatMessage({
              id: "admin.report.outOf",
              values: { done: night.sourcesRead, all: night.sourcesPlanned },
            }),
          },
          ...nightCounts(night).map(({ kind, count }) => ({
            label: formatMessage({ id: `admin.report.${kind}` }),
            value: formatNumber(count),
          })),
          {
            label: formatMessage({ id: "admin.report.aiReadings" }),
            value: formatMessage({
              id: "admin.report.outOf",
              values: { done: night.aiReadings, all: night.maxAiReadings },
            }),
          },
          {
            label: formatMessage({ id: "admin.report.aiCost" }),
            value:
              night.aiCostUsdMicros === null
                ? formatMessage({ id: "admin.report.unknown" })
                : usd(night.aiCostUsdMicros),
          },
        ]}
      />
      {night.failures.length > 0 && <Failures failures={night.failures} />}
    </>
  );
}

function Failures({ failures }: { failures: NightReport["failures"] }) {
  const { formatMessage } = useI18n();
  const pages = useListPages(failures, { name: "failures" });
  return (
    <ListGroup
      title={formatMessage({ id: "admin.report.failures" })}
      pagination={pages.pagination}
    >
      {pages.items.map((failure) => (
        <FailureRow key={failure.sourceId} failure={failure} />
      ))}
    </ListGroup>
  );
}

function FailureRow({ failure }: { failure: NightFailure }) {
  const { formatMessage, formatDate } = useI18n();
  const countryName = useCountryName();
  return (
    <li className="not-last:border-b">
      <Link
        to={adminPaths.source(failure.countryCode, failure.sourceId)}
        className={listRowClassName}
      >
        <TriangleAlertIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-warning"
        />
        <span className="flex min-w-0 flex-1 flex-col text-xs text-muted-foreground">
          <span className="line-clamp-2 text-sm font-medium wrap-anywhere text-foreground">
            {failure.name}, {countryName(failure.countryCode)}
          </span>
          <span>
            {formatMessage({ id: `admin.source.problem.${failure.problem}` })}
          </span>
          <span>
            {formatMessage({
              id: "admin.source.failedNights",
              values: { count: failure.failedNights },
            })}{" "}
            {failure.lastReadOn &&
              formatMessage({
                id: "admin.source.lastRead",
                values: {
                  date: formatDate(failure.lastReadOn, { dateStyle: "medium" }),
                },
              })}
          </span>
        </span>
        <ChevronRightIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-muted-foreground"
        />
      </Link>
    </li>
  );
}
