import { useState } from "react";
import { useLocation, useParams } from "react-router-dom";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { isoDay } from "@/modules/candidate/offers/models/JobOffer";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  alertSearchOf,
  daysAgo,
  groupOffers,
  isUncompared,
  jobInSentence,
  jobSearchPollingInterval,
  ofJobInFrench,
  searchPhase,
  VISIBLE_COUNT,
  type FoundOffer,
  type OfferGroup,
} from "../../../models/JobSearch";
import { priceOfOffers } from "../../../models/SearchChoices";
import {
  jobSearchesApi,
  useGetMyJobSearchQuery,
} from "../../api/jobSearchesApi";
import { usePeriodLabel } from "../components/usePeriodLabel";
import { useRequestJobSearch } from "../components/useRequestJobSearch";
import { jobSearchesErrorMessage } from "../jobSearchesErrorMessage";
import { useOpenFoundOffer } from "./useOpenFoundOffer";

/**
 * UC-096, écrans 9 à 12 : la recherche se relit toutes les 2 s tant qu'elle
 * cherche (R11 : on peut partir et revenir), puis ses offres, ou le
 * remboursement et la suite.
 */
export function useSearchPage() {
  // 1. Contexte
  const { searchId = "" } = useParams();
  const location = useLocation();
  const {
    formatDate,
    formatMessage,
    formatRelativeTime,
    language: appLanguage,
  } = useI18n();
  const language = toUiLanguage(appLanguage);
  const countryName = useCountryName();
  const periodLabel = usePeriodLabel();
  const { request, sending, error: requestError } = useRequestJobSearch();
  const opener = useOpenFoundOffer(searchId);

  // 3. État local
  const [expanded, setExpanded] = useState<OfferGroup["level"][]>([]);
  const [today] = useState(() => isoDay(new Date()));

  // 4. Lectures
  const cached =
    jobSearchesApi.endpoints.getMyJobSearch.useQueryState(searchId);
  const query = useGetMyJobSearchQuery(searchId, {
    pollingInterval: jobSearchPollingInterval(cached.data?.status),
    refetchOnMountOrArgChange: true,
  });
  const search = query.data;
  const creditsQuery = useGetMyCreditsQuery();
  const { data: me } = useGetMeQuery();

  // 5. Dérivées
  const phase = search ? searchPhase(search) : null;
  const names = search
    ? {
        job: jobInSentence(search.job),
        ofJob: ofJobInFrench(search.job),
        place:
          search.countryCode === ""
            ? formatMessage({ id: "jobSearches.place.worldwideIn" })
            : search.town
              ? formatMessage({
                  id: "jobSearches.place.town",
                  values: { town: search.town },
                })
              : formatMessage({
                  id: "jobSearches.place.country",
                  values: { country: countryName(search.countryCode) },
                }),
      }
    : { job: "", ofJob: "", place: "" };
  const period = () => {
    if (!search?.from || !search.to)
      return formatMessage({ id: "jobSearches.results.lastMonth" });
    const { isOneDay, text } = periodLabel(search.from, search.to);
    return formatMessage({
      id: isOneDay
        ? "jobSearches.results.publishedOn"
        : "jobSearches.results.publishedFrom",
      values: { dates: text },
    });
  };
  const published = (offer: FoundOffer) => {
    const days = daysAgo(offer.postedOn, today);
    if (days === null)
      return formatMessage({ id: "jobSearches.results.undated" });
    const text =
      days < 30
        ? formatRelativeTime(-days, "day", { numeric: "auto" })
        : formatDate(offer.postedOn ?? "", { day: "numeric", month: "long" });
    return text.charAt(0).toUpperCase() + text.slice(1);
  };
  const retryTown = (town: string) => {
    if (search)
      void request({
        job: search.job,
        countryCode: search.countryCode,
        town,
        offers: search.requestedOffers,
        isRemote: search.isRemote,
        from: search.from,
        to: search.to,
        language,
        tailoredCvId: search.tailoredCvId,
      });
  };
  const error = requestError ?? opener.error;
  const isReused =
    (location.state as { reused?: boolean } | null)?.reused === true;

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: !search && !query.isError,
    isError: query.isError && !search,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    phase,
    alertSearch: search ? alertSearchOf(search, me?.countryCode) : null,
    isReused,
    names,
    count: search?.offers.length ?? 0,
    /** Le reste de la phrase : à distance, et la période. */
    criteria: search
      ? [
          ...(search.isRemote
            ? [formatMessage({ id: "jobSearches.results.remoteOnly" })]
            : []),
          period(),
        ].join(", ")
      : "",
    /** R2 : moins d'offres que demandé, une partie des crédits est rendue. */
    partialRefund:
      // Rouverte sans débit : rien ne vient d'être pris ni rendu.
      !isReused && search && search.refundedCredits > 0
        ? {
            found: search.offers.length,
            requested: search.requestedOffers,
            taken: search.price,
            refunded: search.refundedCredits,
          }
        : null,
    isUncompared: isUncompared(search?.offers ?? []),
    groups: groupOffers(search?.offers ?? []).map((group) => {
      const shown = expanded.includes(group.level)
        ? group.offers
        : group.offers.slice(0, VISIBLE_COUNT);
      return {
        level: group.level,
        count: group.offers.length,
        hiddenCount: group.offers.length - shown.length,
        offers: shown.map((offer) => ({
          offer,
          employer: [offer.company, offer.location]
            .filter((part) => part.trim() !== "")
            .join(", "),
          published: published(offer),
          isOpening: opener.openingId === offer.id,
        })),
      };
    }),
    expand: (level: OfferGroup["level"]) =>
      setExpanded((levels) => [...levels, level]),
    opener,
    /** Sans ville choisie, « tout le pays » a déjà été cherché. */
    wholeCountry:
      search && search.town !== ""
        ? formatMessage({
            id: "jobSearches.form.wholeCountry",
            values: {
              code: search.countryCode,
              country: countryName(search.countryCode),
            },
          })
        : null,
    cost: search ? priceOfOffers(search.requestedOffers) : 0,
    balance: creditsQuery.isFetching ? undefined : creditsQuery.data?.balance,
    searchWholeCountry: () => retryTown(""),
    searchAgain: () => retryTown(search?.town ?? ""),
    changeJobHref: candidatePaths.findOffers(search?.tailoredCvId ?? null),
    sending,
    errorMessage: error ? jobSearchesErrorMessage(error, formatMessage) : null,
    // Une recherche refusée se relance par le bouton principal de `NoOffer`.
    retryOpening: requestError ? undefined : opener.retry,
  };
}

export type SearchPageBehavior = ReturnType<typeof useSearchPage>;
