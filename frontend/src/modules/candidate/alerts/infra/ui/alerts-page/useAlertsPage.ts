import { useState } from "react";
import { useLocation } from "react-router-dom";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { useGetJobSearchOptionsQuery } from "@/modules/candidate/job-searches/infra/api/jobSearchesApi";
import {
  daysAgo,
  missingCredits,
} from "@/modules/candidate/job-searches/models/JobSearch";
import { isoDay } from "@/modules/candidate/offers/models/JobOffer";
import { useListPages } from "@/shared/hooks/usePaging";
import { SHORT_PAGE_SIZES } from "@/shared/utils/pagination";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  canAddAlert,
  purchaseOfOthers,
  type AlertOffer,
  type JobAlert,
} from "../../../models/Alert";
import {
  useGetMyJobAlertsQuery,
  useGetMyNotificationsQuery,
} from "../../api/alertsApi";

/** Des cartes, deux par ligne sur ordinateur. */
const OFFER_PAGE_SIZES = [6, 12, 24];

/** UC-103, UC-104 (E22) : dates limites, nouvelles offres et mes alertes. */
export function useAlertsPage() {
  // 1. Contexte
  const location = useLocation();
  const { formatDate, formatMessage, formatRelativeTime, language } = useI18n();
  const countryName = useCountryName();

  // 3. État local
  const [today] = useState(() => isoDay(new Date()));

  // 4. Lectures
  const alertsQuery = useGetMyJobAlertsQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const notificationsQuery = useGetMyNotificationsQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const options = useGetJobSearchOptionsQuery({
    language: toUiLanguage(language),
    tailoredCvId: null,
  }).data;
  const balance = useGetMyCreditsQuery().data?.balance;
  const data = alertsQuery.isError ? undefined : alertsQuery.data;
  const settings = notificationsQuery.isError
    ? undefined
    : notificationsQuery.data;

  // 5. Dérivées
  const offers = useListPages(data?.offers ?? [], { sizes: OFFER_PAGE_SIZES });
  const deadlines = useListPages(settings?.deadlines ?? [], {
    name: "deadlines",
    sizes: SHORT_PAGE_SIZES,
  });
  const alerts = data?.alerts ?? [];
  const published = (offer: AlertOffer) => {
    const days = daysAgo(offer.postedOn, today);
    if (days === null) return null;
    const text =
      days < 30
        ? formatRelativeTime(-days, "day", { numeric: "auto" })
        : formatDate(offer.postedOn ?? "", { day: "numeric", month: "long" });
    return text.charAt(0).toUpperCase() + text.slice(1);
  };
  const wholeCountry = options?.countryCode
    ? formatMessage({
        id: "jobSearches.form.wholeCountry",
        values: {
          code: options.countryCode,
          country: countryName(options.countryCode),
        },
      })
    : formatMessage({ id: "alerts.wholeCountry" });
  const describe = (alert: JobAlert) =>
    [
      alert.town || wholeCountry,
      formatMessage({
        id: `alerts.contracts.${alert.contractType || "any"}`,
      }),
    ].join(", ");

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: alertsQuery.isLoading,
    isError: alertsQuery.isError,
    error: alertsQuery.error,
    isRetrying: alertsQuery.isFetching,
    retry: () => void alertsQuery.refetch(),
    justCreated:
      (location.state as { created?: boolean } | null)?.created === true,
    settings,
    settingsError: notificationsQuery.isError ? notificationsQuery.error : null,
    isRetryingSettings: notificationsQuery.isFetching,
    retrySettings: () => void notificationsQuery.refetch(),
    deadlinePages: deadlines.pagination,
    deadlines: deadlines.items.map((offer) => ({
      offerId: offer.offerId,
      title: offer.title,
      company: offer.company,
      before: formatMessage({
        id: "alerts.deadlines.before",
        values: {
          date: formatDate(offer.deadline, {
            day: "numeric",
            month: "long",
            timeZone: "UTC",
          }),
        },
      }),
      href: candidatePaths.offer(offer.offerId),
    })),
    offerPages: offers.pagination,
    offers: offers.items.map((offer) => ({
      offer,
      employer: [offer.company, offer.location]
        .filter((part) => part.trim() !== "")
        .join(", "),
      published: published(offer),
    })),
    alerts: alerts.map((alert) => ({
      id: alert.id,
      job: alert.job,
      detail: describe(alert),
      isWaiting: alert.isWaiting,
      href: candidatePaths.alert(alert.id),
    })),
    maxFreeOffers: data?.maxFreeOffers ?? 0,
    /** UC-121 A3 : ce que chaque alerte a encore ce matin, à acheter. */
    others: alerts
      .filter((alert) => alert.others.offers > 0)
      .map((alert) => {
        const purchase = purchaseOfOthers(alert.others);
        return {
          alertId: alert.id,
          from: [alert.job, alert.town || wholeCountry].join(", "),
          waiting: alert.others.offers,
          ...purchase,
          missing: missingCredits(balance, purchase.credits),
        };
      }),
    /** Sans alerte ni CV global, la première chose à faire est le CV. */
    needsCv: alerts.length === 0 && options?.hasCv === false,
    isEmpty: alerts.length === 0,
    canAdd: data !== undefined && canAddAlert(data),
    maxAlerts: data?.maxAlerts ?? 0,
    newAlertHref: candidatePaths.newAlert(),
    createCvHref: candidatePaths.cvGuided,
  };
}

export type AlertsPageBehavior = ReturnType<typeof useAlertsPage>;
