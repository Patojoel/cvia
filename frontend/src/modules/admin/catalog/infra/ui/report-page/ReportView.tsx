import { Busy } from "@/components/feedback/Busy";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Field, FieldLabel } from "@/components/ui/field";
import { QueryError } from "@/components/ui/query-error";
import { SelectOptions } from "@/components/ui/select";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { firstDay } from "../../../models/SearchMonth";
import { MonthReport } from "./components/MonthReport";
import { NightCard } from "./components/NightCard";
import { useReportPage, type ReportPageBehavior } from "./useReportPage";

/** UC-122 : ce que la recherche donne, coûte et rapporte, sans aucun nom. */
export function ReportView() {
  const { formatMessage } = useI18n();
  const page = useReportPage();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      {page.isNightLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.report" })} />
      ) : page.nightError ? (
        <QueryError error={page.nightError} onRetry={page.retryNight} />
      ) : (
        <NightCard night={page.night} />
      )}

      <MonthChoice page={page} />
      {page.isMonthLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.report" })} />
      ) : page.monthError ? (
        <QueryError error={page.monthError} onRetry={page.retryMonth} />
      ) : (
        page.report &&
        page.ai && (
          <Busy busy={page.isMonthRefetching} className="flex flex-col gap-3">
            <MonthReport report={page.report} ai={page.ai} />
          </Busy>
        )
      )}
    </section>
  );
}

function MonthChoice({ page }: { page: ReportPageBehavior }) {
  const { formatMessage, formatDate } = useI18n();
  return (
    <Field>
      <FieldLabel htmlFor="report-month">
        {formatMessage({ id: "admin.report.month" })}
      </FieldLabel>
      <SelectOptions
        id="report-month"
        value={page.month}
        onChange={page.setMonth}
        options={page.months.map((value) => ({
          value,
          label: formatDate(firstDay(value), {
            month: "long",
            year: "numeric",
          }),
        }))}
      />
    </Field>
  );
}
