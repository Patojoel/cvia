import { useState } from "react";
import { useSearchParams } from "react-router-dom";

import { canRetry } from "@/shared/errors/canRetry";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { useListMyTailoredCvsQuery } from "@/modules/candidate/cvs/infra/api/tailoredCvsApi";
import { isoDay } from "@/modules/candidate/offers/models/JobOffer";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  missingCredits,
  readyTailoredCvs,
  type JobSearchPrice,
} from "../../../models/JobSearch";
import { priceFor } from "../../../models/SearchChoices";
import { useGetJobSearchOptionsQuery } from "../../api/jobSearchesApi";
import { useRequestJobSearch } from "../components/useRequestJobSearch";
import { jobSearchesErrorMessage } from "../jobSearchesErrorMessage";
import { useSearchPeriod } from "./useSearchPeriod";
import { useSearchPlace } from "./useSearchPlace";

const NONE: string[] = [];
const NO_PRICES: JobSearchPrice[] = [];

export type SearchSource = "global" | "tailored";

/**
 * UC-112 : le métier, le lieu, la période, le nombre d'offres et le CV de
 * départ. Le lieu et la période ont leur propre hook.
 */
export function useSearchFormPage() {
  // 1. Paramètres et outils
  const { formatMessage, language: appLanguage } = useI18n();
  const language = toUiLanguage(appLanguage);
  const [params] = useSearchParams();
  const fromCv = params.get("cv");
  const { request, sending, error } = useRequestJobSearch();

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

  // 5. Dérivées
  const jobs = options?.jobs ?? NONE;
  const job = typedJob ?? jobs[0] ?? "";
  const prices = options?.prices ?? NO_PRICES;
  const price = priceFor(prices, place.offers);
  const missing = missingCredits(balance, price.credits);
  // Les métiers affichés sont ceux du CV choisi, pas encore ceux du précédent.
  const isSwitching = query.isFetching && query.currentData === undefined;
  const needsCv = source === "tailored" && tailoredCvId === null;
  const tailoredCvs = (readyCvs ?? []).map(({ id, title }) => ({ id, title }));

  // 6. Actions
  const canSubmit =
    job.trim() !== "" && !needsCv && !isSwitching && !sending && missing === 0;
  const submit = () =>
    void request({
      job: job.trim(),
      countryCode: place.countryCode,
      town: place.town.trim(),
      offers: price.offers,
      isRemote: place.isRemote,
      ...period.dates,
      language,
      tailoredCvId,
    });

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: query.isLoading,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    isClosed: options?.isOpen === false,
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
    prices: prices.length > 0 ? prices : [price],
    offers: price.offers,
    cost: price.credits,
    missing,
    canSubmit,
    sending,
    errorMessage: error ? jobSearchesErrorMessage(error, formatMessage) : null,
    submit,
    /** La même demande garde son id et sa clé ; changée, elle en prend d'autres. */
    retrySubmit: canRetry(error) && canSubmit ? submit : undefined,
  };
}

export type SearchFormPageBehavior = ReturnType<typeof useSearchFormPage>;
