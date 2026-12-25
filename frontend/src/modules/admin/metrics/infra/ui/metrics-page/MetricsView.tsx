import { Busy } from "@/components/feedback/Busy";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Field, FieldLabel } from "@/components/ui/field";
import {
  NativeSelect,
  NativeSelectOption,
} from "@/components/ui/native-select";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { SegmentedChoice } from "../../../../components/SegmentedChoice";
import { StatCard } from "../../../../components/StatCard";
import { TargetNote } from "../../../../components/TargetNote";
import { METRIC_PERIODS } from "../../../models/BetaMetric";
import { useMetricsPage, type MetricsPageBehavior } from "./useMetricsPage";

/** A09 : les indicateurs de la bêta, en nombres agrégés seulement (R4). */
export function MetricsView() {
  const { formatMessage } = useI18n();
  const page = useMetricsPage();

  return (
    <section className="mx-auto flex w-full max-w-4xl flex-1 flex-col gap-3">
      <Filters page={page} />
      {page.isLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.metrics" })} />
      ) : page.isError ? (
        <QueryError error={page.error} onRetry={page.retry} />
      ) : (
        <Busy busy={page.isRefetching} className="flex flex-col gap-3">
          <dl className="grid grid-cols-2 gap-3 md:grid-cols-3">
            {page.measured.map((metric) => (
              <StatCard
                key={metric.code}
                label={formatMessage({ id: `admin.metric.${metric.code}` })}
                value={metric.value}
                muted={metric.isUnknown}
              >
                <span>{metric.detail}</span>
                <TargetNote text={metric.target} reached={metric.reached} />
              </StatCard>
            ))}
          </dl>
          <p className="px-1 text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "admin.metrics.targets" })}
          </p>
          {page.notMeasured.length > 0 && (
            <section className="flex flex-col gap-2">
              <h2 className="px-1 text-base font-semibold">
                {formatMessage({ id: "admin.metrics.later" })}
              </h2>
              <dl className="grid grid-cols-2 gap-3 md:grid-cols-3">
                {page.notMeasured.map((code) => (
                  <StatCard
                    key={code}
                    label={formatMessage({ id: `admin.metric.${code}` })}
                    value={formatMessage({ id: "admin.metrics.notMeasured" })}
                    muted
                  />
                ))}
              </dl>
            </section>
          )}
        </Busy>
      )}
    </section>
  );
}

function Filters({ page }: { page: MetricsPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <>
      <SegmentedChoice
        label={formatMessage({ id: "admin.period.label" })}
        value={page.period}
        options={METRIC_PERIODS.map((value) => ({
          value,
          label: formatMessage({ id: `admin.period.${value}` }),
        }))}
        onChange={page.setPeriod}
      />
      <SegmentedChoice
        label={formatMessage({ id: "admin.metrics.language" })}
        value={page.language}
        options={(["all", "fr", "en"] as const).map((value) => ({
          value,
          label: formatMessage({
            id:
              value === "all"
                ? "admin.metrics.allLanguages"
                : `admin.language.${value}`,
          }),
        }))}
        onChange={page.setLanguage}
      />
      {page.countries.length > 0 && (
        <Field>
          <FieldLabel htmlFor="metrics-country">
            {formatMessage({ id: "admin.country.label" })}
          </FieldLabel>
          <NativeSelect
            id="metrics-country"
            value={page.countryCode}
            onChange={(event) => page.setCountryCode(event.target.value)}
          >
            <NativeSelectOption value="">
              {formatMessage({ id: "admin.metrics.allCountries" })}
            </NativeSelectOption>
            {page.countries.map((country) => (
              <NativeSelectOption key={country.code} value={country.code}>
                {country.label}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </Field>
      )}
    </>
  );
}
