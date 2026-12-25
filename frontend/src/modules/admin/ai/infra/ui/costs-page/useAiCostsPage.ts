import { useState } from "react";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { isAiJobKind } from "../../../../accounts/models/SupportAccount";
import type { StatPeriod } from "../../../../models/period";
import {
  isCostGroup,
  ratioIssue,
  type AiCostLine,
  type CostGroup,
} from "../../../models/AiCosts";
import { useGetAiCostsQuery } from "../../api/aiApi";
import { useUsageText } from "../useUsageText";

/** UC-083 : les coûts d'une période, rangés selon le regroupement choisi. */
export function useAiCostsPage() {
  const { formatMessage } = useI18n();
  const countryName = useCountryName();
  const text = useUsageText();
  const [period, setPeriod] = useState<StatPeriod>("30d");
  const [groupBy, setGroupBy] = useState<CostGroup>("action");
  const query = useGetAiCostsQuery(
    { period, groupBy },
    { refetchOnMountOrArgChange: true },
  );
  // Sans l'ancienne réponse : ses lignes ne se nomment pas comme les nouvelles.
  const costs = query.isError ? undefined : query.currentData;

  const nameOf = ({ key }: AiCostLine): string => {
    if (key === null) return formatMessage({ id: "admin.costs.noAccount" });
    switch (groupBy) {
      case "action":
        return isAiJobKind(key)
          ? formatMessage({ id: `admin.job.${key}` })
          : key;
      case "prompt_version":
        return text.promptVersion(key);
      case "country":
        return countryName(key);
      case "language":
        return formatMessage({
          id: `admin.language.${key === "en" ? "en" : "fr"}`,
        });
      case "model":
        return key;
    }
  };

  return {
    period,
    setPeriod,
    groupBy,
    chooseGroup: (value: string) => {
      if (isCostGroup(value)) setGroupBy(value);
    },
    costs,
    ratioIssue: costs ? ratioIssue(costs) : null,
    nameOf,
    detailOf: (line: AiCostLine) => text.usage(line),
    isLoading: !costs && query.isFetching,
    isRefetching: !!costs && query.isFetching,
    isError: query.isError,
    error: query.error,
    isEmpty: costs?.totals.calls === 0 && costs.revenue.length === 0,
    retry: () => void query.refetch(),
  };
}

export type AiCostsPageBehavior = ReturnType<typeof useAiCostsPage>;
