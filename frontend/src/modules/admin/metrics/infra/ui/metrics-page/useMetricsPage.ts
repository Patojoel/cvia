import { useState } from "react";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useListCountrySettingsQuery } from "../../../../billing/infra/api/billingApi";
import { useAmounts } from "../../../../components/useAmounts";
import type { StatPeriod } from "../../../../models/period";
import {
  isShare,
  reachesTarget,
  targetIsMaximum,
  type BetaMetric,
  type MetricLanguage,
} from "../../../models/BetaMetric";
import { useGetBetaMetricsQuery } from "../../api/metricsApi";

/** UC-085 : les indicateurs d'une période, par pays et par langue. */
export function useMetricsPage() {
  const { formatMessage, formatNumber } = useI18n();
  const { usd, percent } = useAmounts();
  const countryName = useCountryName();
  const [period, setPeriod] = useState<StatPeriod>("30d");
  const [language, setLanguage] = useState<MetricLanguage | "all">("all");
  const [countryCode, setCountryCode] = useState("");
  const countries = useListCountrySettingsQuery();
  const query = useGetBetaMetricsQuery(
    {
      period,
      countryCode: countryCode || null,
      language: language === "all" ? null : language,
    },
    { refetchOnMountOrArgChange: true },
  );
  const metrics = query.isError ? undefined : query.data;

  const amount = (metric: BetaMetric, value: number) =>
    isShare(metric.code)
      ? percent(value)
      : formatNumber(value, { maximumFractionDigits: 1 });
  /** Le coût de l'IA se compte en micro-dollars, le reste en nombres entiers. */
  const count = (metric: BetaMetric, value: number | null) => {
    if (value === null) return formatMessage({ id: "admin.metrics.unknown" });
    return metric.code === "ai_cost_to_revenue"
      ? usd(value)
      : formatNumber(value);
  };

  return {
    period,
    setPeriod,
    language,
    setLanguage,
    countryCode,
    setCountryCode,
    /** Un seul pays ouvert : rien à choisir. */
    countries:
      (countries.data?.length ?? 0) > 1
        ? (countries.data ?? []).map(({ code }) => ({
            code,
            label: countryName(code),
          }))
        : [],
    measured: (metrics ?? [])
      .filter((metric) => metric.measured)
      .map((metric) => ({
        code: metric.code,
        value:
          metric.value === null
            ? formatMessage({ id: "admin.metrics.noData" })
            : amount(metric, metric.value),
        isUnknown: metric.value === null,
        detail: formatMessage({
          id: `admin.metric.${metric.code}.detail`,
          values: {
            numerator: count(metric, metric.numerator),
            denominator: count(metric, metric.denominator),
          },
        }),
        target: formatMessage({
          id: targetIsMaximum(metric.code)
            ? "admin.target.below"
            : "admin.target.atLeast",
          values: { target: amount(metric, metric.target) },
        }),
        reached: reachesTarget(metric),
      })),
    notMeasured: (metrics ?? [])
      .filter((metric) => !metric.measured)
      .map((metric) => metric.code),
    isLoading: query.isLoading,
    isRefetching: query.isFetching && !query.isLoading,
    isError: query.isError,
    error: query.error,
    retry: () => void query.refetch(),
  };
}

export type MetricsPageBehavior = ReturnType<typeof useMetricsPage>;
