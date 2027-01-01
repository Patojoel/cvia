import { useState } from "react";
import { useLocation, useParams } from "react-router-dom";

import { canRetry } from "@/shared/errors/canRetry";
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
  missingCredits,
  ofJobInFrench,
  partialRefund,
  searchPhase,
  VISIBLE_COUNT,
  type FoundOffer,
  type OfferGroup,
} from "../../../models/JobSearch";
import { priceOfOffers } from "../../../models/SearchChoices";
import { canSearchElsewhere } from "../../../models/SearchCount";
import {
  jobSearchesApi,
  useGetMyJobSearchQuery,
} from "../../api/jobSearchesApi";
import { usePeriodLabel } from "../components/usePeriodLabel";
import { usePlaceLabel } from "../components/usePlaceLabel";
import { useRequestJobSearch } from "../components/useRequestJobSearch";
import { jobSearchesErrorMessage } from "../jobSearchesErrorMessage";
import { useOpenFoundOffer } from "./useOpenFoundOffer";
import { useSearchFollowUps } from "./useSearchFollowUps";

/** L'achat vient d'apporter la recherche : inutile de la relire aussitôt. */
const FRESH_SECONDS = 5;

/**
 * UC-096 et UC-121 : la recherche se relit toutes les 2 s tant qu'il se passe
 * quelque chose (on peut partir et revenir). Ses offres d'abord, leur tri
 * ensuite, puis chercher ailleurs ; ou le remboursement et la suite.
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
  const placeLabel = usePlaceLabel();
  const { request, sending, error: requestError } = useRequestJobSearch();
  const opener = useOpenFoundOffer(searchId);
  const followUps = useSearchFollowUps(searchId);

  // 3. État local
  const [expanded, setExpanded] = useState<OfferGroup["level"][]>([]);
  const [today] = useState(() => isoDay(new Date()));

  // 4. Lectures
  const cached =
    jobSearchesApi.endpoints.getMyJobSearch.useQueryState(searchId);
  const query = useGetMyJobSearchQuery(searchId, {
    pollingInterval: jobSearchPollingInterval(cached.data),
    refetchOnMountOrArgChange: FRESH_SECONDS,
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
        place: placeLabel(search),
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
  const searchAgain = (town: string, isElsewhere: boolean) => {
    if (search)
      void request({
        job: search.job,
        countryCode: search.countryCode,
        town,
        offers: search.requestedOffers,
        isElsewhere,
        isRemote: search.isRemote,
        from: search.from,
        to: search.to,
        language,
        tailoredCvId: search.tailoredCvId,
      });
  };
  const count = search?.offers.length ?? 0;
  const balance = creditsQuery.isFetching
    ? undefined
    : creditsQuery.data?.balance;
  const failure = (what: "elsewhere" | "ranking") => {
    const error = followUps.failed?.what === what && followUps.failed.error;
    return error ? jobSearchesErrorMessage(error, formatMessage) : null;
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
    count,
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
      !isReused && search ? partialRefund(search) : null,
    isUncompared: search ? isUncompared(search) : false,
    /** UC-121 R6 : le tri arrive après les offres ; en échec, elles restent. */
    ranking: {
      isRunning: search?.ranking === "running",
      hasFailed: search?.ranking === "failed",
      retry: followUps.rank,
      isSending: followUps.sending === "ranking",
      errorMessage: failure("ranking"),
    },
    /** R8 : compléter ailleurs ; `offer` est `null` s'il n'y a rien à proposer. */
    elsewhere: {
      state: search?.elsewhere.state ?? "none",
      offer:
        search &&
        search.elsewhere.state !== "running" &&
        canSearchElsewhere(search.elsewhere)
          ? {
              count: search.elsewhere.offers,
              total: count + search.elsewhere.offers,
              cost: search.elsewhere.maxCredits,
              missing: missingCredits(balance, search.elsewhere.maxCredits),
            }
          : null,
      result: {
        found: search?.elsewhere.foundOffers ?? 0,
        refunded: search?.elsewhere.refundedCredits ?? 0,
        total: count,
        price: search?.price ?? 0,
      },
      ask: followUps.searchElsewhere,
      isSending: followUps.sending === "elsewhere",
      errorMessage: failure("elsewhere"),
      retry:
        followUps.failed?.what === "elsewhere" &&
        canRetry(followUps.failed.error)
          ? followUps.searchElsewhere
          : undefined,
    },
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
    refunded: search
      ? search.refundedCredits || priceOfOffers(search.requestedOffers)
      : 0,
    balance,
    // Notre base répond pour tout le pays ; à la ville, elle n'avait rien.
    searchWholeCountry: () => searchAgain("", false),
    searchAgain: () => searchAgain(search?.town ?? "", true),
    changeJobHref: candidatePaths.findOffers(search?.tailoredCvId ?? null),
    sending,
    errorMessage: error ? jobSearchesErrorMessage(error, formatMessage) : null,
    // Une recherche refusée se relance par le bouton principal de `NoOffer`.
    retryOpening: requestError ? undefined : opener.retry,
  };
}

export type SearchPageBehavior = ReturnType<typeof useSearchPage>;
