import { useState } from "react";
import { useSearchParams } from "react-router-dom";

import { canRetry } from "@/shared/errors/canRetry";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { useListMyTailoredCvsQuery } from "@/modules/candidate/cvs/infra/api/tailoredCvsApi";
import { isoDay } from "@/modules/candidate/offers/models/JobOffer";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  alertSearchOf,
  isSearchClosed,
  jobInSentence,
  missingCredits,
  ofJobInFrench,
  reachedLimit,
  readyTailoredCvs,
} from "../../../models/JobSearch";
import { canSearchElsewhere, purchaseOf } from "../../../models/SearchCount";
import { useGetJobSearchOptionsQuery } from "../../api/jobSearchesApi";
import { usePeriodLabel } from "../components/usePeriodLabel";
import { usePlaceLabel } from "../components/usePlaceLabel";
import { useRequestJobSearch } from "../components/useRequestJobSearch";
import { jobSearchesErrorMessage } from "../jobSearchesErrorMessage";
import { useSearchCount } from "./useSearchCount";
import { useSearchPeriod } from "./useSearchPeriod";
import { EVERYWHERE, useSearchPlace } from "./useSearchPlace";

const NONE: string[] = [];

export type SearchSource = "global" | "tailored";

/**
 * UC-112 et UC-121 : le métier, le lieu, la période et le CV de départ, puis
 * ce qui attend le candidat, et son prix. Le lieu, la période et le compte ont
 * leur propre hook.
 */
export function useSearchFormPage() {
  // 1. Paramètres et outils
  const { formatMessage, language: appLanguage } = useI18n();
  const language = toUiLanguage(appLanguage);
  const [params] = useSearchParams();
  const fromCv = params.get("cv");
  const { request, sending, error } = useRequestJobSearch();
  const periodLabel = usePeriodLabel();
  const placeLabel = usePlaceLabel();
  const countryName = useCountryName();

  // 3. État local ; métier `null` : pas encore touché.
  const [source, setSource] = useState<SearchSource>(
    fromCv ? "tailored" : "global",
  );
  const [pickedCv, setPickedCv] = useState(fromCv);
  const [typedJob, setTypedJob] = useState<string | null>(null);
  const [today] = useState(() => isoDay(new Date()));

  // 4. Lectures
  const cvsQuery = useListMyTailoredCvsQuery();
  const cards = cvsQuery.isError ? undefined : cvsQuery.data;
  const readyCvs = readyTailoredCvs(cards);
  const tailoredCvId =
    source === "global"
      ? null
      : pickedCv &&
          (readyCvs === undefined || readyCvs.some((cv) => cv.id === pickedCv))
        ? pickedCv
        : (readyCvs?.[0]?.id ?? null);
  const query = useGetJobSearchOptionsQuery(
    { language, tailoredCvId },
    { refetchOnMountOrArgChange: true },
  );
  const options = query.data;
  const balance = useGetMyCreditsQuery().data?.balance;
  const place = useSearchPlace(options);
  const period = useSearchPeriod(today);
  const jobs = options?.jobs ?? NONE;
  const job = typedJob ?? jobs[0] ?? "";
  const isClosed = options !== undefined && isSearchClosed(options);
  const criteria = {
    job: job.trim(),
    countryCode: place.countryCode,
    town: place.town.trim(),
    isRemote: place.isRemote,
    ...period.dates,
  };
  const counter = useSearchCount(
    criteria,
    options?.hasCv === true && !isClosed,
  );

  // 5. Dérivées
  const { count, phase } = counter;
  const purchase = count ? purchaseOf(count, place.offers) : null;
  const missing = purchase ? missingCredits(balance, purchase.credits) : 0;
  const limit = reachedLimit(options, purchase);
  // Les métiers affichés sont ceux du CV choisi, pas encore ceux du précédent.
  const isSwitching = query.isFetching && query.currentData === undefined;
  const needsCv = source === "tailored" && tailoredCvId === null;
  const tailoredCvs = (readyCvs ?? []).map(({ id, title }) => ({ id, title }));
  const names = {
    job: jobInSentence(criteria.job),
    ofJob: ofJobInFrench(criteria.job),
    place: placeLabel(criteria),
    country: place.countryLabel,
  };
  const dateOf = (day: string) => periodLabel(day, day).text;
  const wholeCountry = formatMessage({
    id: "jobSearches.form.wholeCountry",
    values: { code: place.countryCode, country: place.countryLabel },
  });

  // 6. Actions
  const canSubmit =
    purchase !== null &&
    !needsCv &&
    !isSwitching &&
    !sending &&
    missing === 0 &&
    limit === null;
  const submit = () => {
    if (purchase)
      void request({
        ...criteria,
        offers: purchase.offers,
        isElsewhere: purchase.isElsewhere,
        language,
        tailoredCvId,
      });
  };

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: query.isLoading,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    isClosed,
    closedText: options?.elsewhere.reopensOn
      ? formatMessage({
          id: "jobSearches.form.closedUntil",
          values: { date: dateOf(options.elsewhere.reopensOn) },
        })
      : formatMessage({ id: "jobSearches.form.closed" }),
    hasNoCv: options?.hasCv === false,
    createCvHref: candidatePaths.cvGuided,
    newOfferHref: candidatePaths.newOffer,
    source,
    sourceLabel: formatMessage({
      id:
        source === "global"
          ? "jobSearches.form.globalCv"
          : "jobSearches.form.tailoredCv",
    }),
    isSourceOpenAtStart: fromCv !== null,
    selectSource: (value: string) =>
      setSource(value === "tailored" ? "tailored" : "global"),
    tailoredCvs,
    isLoadingCvs: cvsQuery.isLoading,
    tailoredCvId: tailoredCvId ?? "",
    selectTailoredCv: setPickedCv,
    job,
    writeJob: setTypedJob,
    otherJobs: jobs.filter((choice) => choice !== job),
    place,
    period,
    names,
    /** Ce qui attend le candidat ; `phase` est `null` tant qu'on compte. */
    ready: {
      phase,
      hasJob: counter.hasJob,
      isCounting: counter.isCounting,
      errorMessage: counter.error
        ? jobSearchesErrorMessage(counter.error, formatMessage)
        : null,
      retry: canRetry(counter.error) ? counter.retry : undefined,
      isRetrying: counter.isRetrying,
      offers: count?.offers ?? 0,
      residentsOnly: count?.residentsOnly ?? 0,
      prices: count?.prices ?? [],
      hasElsewhere: count !== undefined && canSearchElsewhere(count.elsewhere),
      /** R4 : la même recherche, plus large, seulement si elle donne des offres. */
      wider: [
        ...(count && count.wholeCountry > 0 && criteria.town !== ""
          ? [
              {
                key: "country",
                label: formatMessage({
                  id: "jobSearches.count.wider",
                  values: { place: wholeCountry, count: count.wholeCountry },
                }),
                pick: () => place.pickTown(EVERYWHERE),
              },
            ]
          : []),
        ...(count && count.longerPeriod > 0
          ? [
              {
                key: "period",
                label: formatMessage({
                  id: "jobSearches.count.wider",
                  values: {
                    place: formatMessage({ id: "jobSearches.count.twoMonths" }),
                    count: count.longerPeriod,
                  },
                }),
                pick: period.widen,
              },
            ]
          : []),
      ],
      alertSearch: alertSearchOf(criteria, options?.countryCode),
      previousHref: count?.previousSearchId
        ? candidatePaths.jobSearch(count.previousSearchId)
        : null,
      reopensOn: count?.elsewhere.reopensOn
        ? dateOf(count.elsewhere.reopensOn)
        : null,
      openCountries: (options?.readyCountries ?? []).map((code) => ({
        code,
        name: countryName(code),
        pick: () => place.pickCountry(code),
      })),
    },
    /** Ce que le bouton principal achète ; `null` : rien à acheter. */
    purchase,
    missing,
    limitMessage: limit
      ? formatMessage({ id: `jobSearches.errors.${limit}` })
      : null,
    canSubmit,
    sending,
    errorMessage: error ? jobSearchesErrorMessage(error, formatMessage) : null,
    submit,
    /** La même demande garde son id et sa clé ; changée, elle en prend d'autres. */
    retrySubmit: canRetry(error) && canSubmit ? submit : undefined,
  };
}

export type SearchFormPageBehavior = ReturnType<typeof useSearchFormPage>;
