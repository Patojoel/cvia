import { skipToken } from "@reduxjs/toolkit/query";
import { useNavigate } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { useAccountSearchForm } from "../../../../accounts/infra/ui/components/useAccountSearchForm";
import { useGetAiCostsQuery } from "../../../../ai/infra/api/aiApi";
import { knownCostMicros } from "../../../../ai/models/AiUsage";
import { useListAuditEntriesInfiniteQuery } from "../../../../audit/infra/api/auditApi";
import {
  useGetCountryPacksQuery,
  useGetCountryPaymentMethodsQuery,
} from "../../../../billing/infra/api/billingApi";
import { useGetCatalogOverviewQuery } from "../../../../catalog/infra/api/catalogApi";
import { useAdminCountry } from "../../../../billing/infra/ui/useAdminCountry";
import { useAmounts } from "../../../../components/useAmounts";
import { adminPaths } from "../../../../routes/adminRoutes";

const LAST_ACTIONS = 3;

/** A01 : la recherche d'abord, puis les tuiles et les dernières actions. */
export function useAdminHome() {
  const { formatMessage } = useI18n();
  const { usd } = useAmounts();
  const navigate = useNavigate();
  const { data: me } = useGetMeQuery();
  const admin = useAdminCountry();
  const countryCode = admin.country?.code ?? skipToken;
  const packs = useGetCountryPacksQuery(countryCode);
  const methods = useGetCountryPaymentMethodsQuery(countryCode);
  const costs = useGetAiCostsQuery({ period: "month", groupBy: "action" });
  const catalog = useGetCatalogOverviewQuery();
  const journal = useListAuditEntriesInfiniteQuery(null, {
    refetchOnMountOrArgChange: true,
  });
  const form = useAccountSearchForm((query, text) => {
    void navigate(adminPaths.accounts, { state: { query, text } });
  });

  const onSale = packs.data?.packs.filter((pack) => pack.isOnSale).length;
  const open = methods.data?.methods.filter((method) => method.isOpen).length;
  const cost = costs.data ? knownCostMicros(costs.data.totals) : null;
  const activeSites = catalog.data?.countries.reduce(
    (total, { sources }) => total + sources.active,
    0,
  );
  const bonus = admin.country?.welcomeBonusCredits;

  /** La précision sous chaque tuile ; rien tant qu'on ne sait pas. */
  const details = {
    accounts: formatMessage({ id: "admin.home.accounts" }),
    packs:
      onSale === undefined
        ? undefined
        : formatMessage({
            id: "admin.home.packs",
            values: { count: onSale },
          }),
    payments:
      open === undefined
        ? undefined
        : formatMessage({
            id: "admin.home.methods",
            values: { count: open },
          }),
    country:
      typeof bonus === "number"
        ? formatMessage({ id: "admin.home.bonus", values: { count: bonus } })
        : undefined,
    sources:
      activeSites === undefined
        ? undefined
        : formatMessage({
            id: "admin.home.sources",
            values: { count: activeSites },
          }),
    costs:
      cost === null
        ? formatMessage({ id: "admin.home.costsUnknown" })
        : formatMessage({
            id: "admin.home.costs",
            values: { cost: usd(cost) },
          }),
    prompts: formatMessage({ id: "admin.home.prompts" }),
    metrics: formatMessage({ id: "admin.home.metrics" }),
    journal: formatMessage({ id: "admin.home.journal" }),
  };

  return {
    form,
    details,
    myId: me?.id,
    countryName: admin.name,
    last: {
      entries: journal.isError
        ? []
        : (journal.data?.pages[0]?.entries.slice(0, LAST_ACTIONS) ?? []),
      isLoading: journal.isLoading,
      isError: journal.isError,
      error: journal.error,
      retry: () => void journal.refetch(),
    },
  };
}

export type AdminHomeBehavior = ReturnType<typeof useAdminHome>;
