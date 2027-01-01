import { useState } from "react";
import { useSearchParams } from "react-router-dom";

import { aiTotal, lastMonths, readMonth } from "../../../models/SearchMonth";
import {
  useGetCatalogOverviewQuery,
  useGetSearchMonthQuery,
} from "../../api/catalogApi";

const MONTHS_BACK = 6;
const RELOAD = { refetchOnMountOrArgChange: true };

/** UC-122 : la dernière nuit, puis le mois choisi. Chacun a sa lecture et sa panne. */
export function useReportPage() {
  const [params, setParams] = useSearchParams();
  // Fixé à l'ouverture : l'écran ne change pas de mois à minuit.
  const [months] = useState(() => lastMonths(new Date(), MONTHS_BACK));
  const month = readMonth(params.get("month"), months);
  const overview = useGetCatalogOverviewQuery(undefined, RELOAD);
  const report = useGetSearchMonthQuery(month, RELOAD);
  const data = report.isError ? undefined : report.currentData;

  return {
    night: overview.isError ? null : (overview.data?.lastNight ?? null),
    isNightLoading: overview.isLoading,
    nightError: overview.isError ? overview.error : null,
    retryNight: () => void overview.refetch(),

    month,
    months,
    setMonth: (value: string) =>
      setParams(value === months[0] ? {} : { month: value }, { replace: true }),
    report: data ?? null,
    ai: data ? aiTotal(data.ai) : null,
    isMonthLoading: !data && report.isFetching,
    isMonthRefetching: !!data && report.isFetching,
    monthError: report.isError ? report.error : null,
    retryMonth: () => void report.refetch(),
  };
}

export type ReportPageBehavior = ReturnType<typeof useReportPage>;
