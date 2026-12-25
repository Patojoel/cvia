import { useState } from "react";
import { useLocation, useParams } from "react-router-dom";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { isoDay } from "@/modules/candidate/offers/models/JobOffer";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  daysAgo,
  groupOffers,
  isUncompared,
  JOB_SEARCH_CREDITS,
  jobInSentence,
  jobSearchPollingInterval,
  ofJobInFrench,
  searchPhase,
  VISIBLE_COUNT,
  type FoundOffer,
  type OfferGroup,
} from "../../../models/JobSearch";
import {
  jobSearchesApi,
  useGetMyJobSearchQuery,
} from "../../api/jobSearchesApi";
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

  // 5. Dérivées
  const phase = search ? searchPhase(search) : null;
  const names = search
    ? {
        job: jobInSentence(search.job),
        ofJob: ofJobInFrench(search.job),
        place: search.town
          ? formatMessage({
              id: "jobSearches.place.town",
              values: { town: search.town },
            })
          : formatMessage({ id: "jobSearches.place.country" }),
      }
    : { job: "", ofJob: "", place: "" };
  const published = (offer: FoundOffer) => {
    const days = daysAgo(offer.postedOn, today);
    if (days === null) return null;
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
        town,
        language,
        tailoredCvId: search.tailoredCvId,
      });
  };
  const error = requestError ?? opener.error;

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: !search && !query.isError,
    isError: query.isError && !search,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    phase,
    /** UC-103 : ce qu'une alerte reprendrait de cette recherche. */
    alertSearch: search && { job: search.job, town: search.town },
    isReused: (location.state as { reused?: boolean } | null)?.reused === true,
    names,
    count: search?.offers.length ?? 0,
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
    cost: JOB_SEARCH_CREDITS,
    balance: creditsQuery.isFetching ? undefined : creditsQuery.data?.balance,
    searchWholeCountry: () => retryTown(""),
    searchAgain: () => retryTown(search?.town ?? ""),
    changeJobHref: candidatePaths.findOffers(search?.tailoredCvId ?? null),
    sending,
    errorMessage: error ? jobSearchesErrorMessage(error, formatMessage) : null,
  };
}

export type SearchPageBehavior = ReturnType<typeof useSearchPage>;
