import { useState } from "react";
import { useSearchParams } from "react-router-dom";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { useListMyTailoredCvsQuery } from "@/modules/candidate/cvs/infra/api/tailoredCvsApi";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  chosenJob,
  chosenTown,
  JOB_SEARCH_CREDITS,
  missingCredits,
  readyTailoredCvs,
} from "../../../models/JobSearch";
import { useGetJobSearchOptionsQuery } from "../../api/jobSearchesApi";
import { useRequestJobSearch } from "../components/useRequestJobSearch";
import { jobSearchesErrorMessage } from "../jobSearchesErrorMessage";

const NONE: string[] = [];

export type SearchSource = "global" | "tailored";

/**
 * UC-096 R4 : le CV de départ, le métier et la ville. Le champ libre l'emporte
 * sur la puce ; toucher une puce le vide.
 */
export function useSearchFormPage() {
  // 1. Paramètres et outils
  const { formatMessage, language: appLanguage } = useI18n();
  const language = toUiLanguage(appLanguage);
  const countryName = useCountryName();
  const [params] = useSearchParams();
  const fromCv = params.get("cv");
  const { request, sending, error } = useRequestJobSearch();

  // 3. État local
  const [source, setSource] = useState<SearchSource>(
    fromCv ? "tailored" : "global",
  );
  const [pickedCv, setPickedCv] = useState(fromCv);
  const [pickedJob, setPickedJob] = useState<string | null>(null);
  const [writtenJob, setWrittenJob] = useState("");
  const [pickedTown, setPickedTown] = useState<string | null>(null);
  const [writtenTown, setWrittenTown] = useState("");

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

  // 5. Dérivées
  const jobs = options?.jobs ?? NONE;
  const towns = options?.towns ?? NONE;
  const job = chosenJob(writtenJob, pickedJob, jobs);
  const town = chosenTown(writtenTown, pickedTown, towns);
  const cost = options?.credits ?? JOB_SEARCH_CREDITS;
  const missing = missingCredits(balance, cost);
  const country = options?.countryCode
    ? formatMessage({
        id: "jobSearches.form.wholeCountry",
        values: {
          code: options.countryCode,
          country: countryName(options.countryCode),
        },
      })
    : "";
  // Les métiers affichés sont ceux du CV choisi, pas encore ceux du précédent.
  const isSwitching = query.isFetching && query.currentData === undefined;
  const needsCv = source === "tailored" && tailoredCvId === null;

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
    selectSource: (value: string) =>
      setSource(value === "tailored" ? "tailored" : "global"),
    tailoredCvs: (readyCvs ?? []).map(({ id, title }) => ({ id, title })),
    isLoadingCvs: cvsQuery.isLoading,
    tailoredCvId: tailoredCvId ?? "",
    selectTailoredCv: setPickedCv,
    jobs,
    chosenJobs: writtenJob.trim() ? NONE : [job],
    pickJob: (choice: string) => {
      setPickedJob(choice);
      setWrittenJob("");
    },
    writtenJob,
    setWrittenJob,
    townChoices: country ? [...towns, country] : towns,
    chosenTowns: writtenTown.trim() ? NONE : [town === "" ? country : town],
    pickTown: (choice: string) => {
      setPickedTown(choice === country ? "" : choice);
      setWrittenTown("");
    },
    writtenTown,
    setWrittenTown,
    cost,
    missing,
    creditsHref: candidatePaths.credits,
    canSubmit:
      job !== "" && !needsCv && !isSwitching && !sending && missing === 0,
    sending,
    errorMessage: error ? jobSearchesErrorMessage(error, formatMessage) : null,
    submit: () => void request({ job, town, language, tailoredCvId }),
  };
}

export type SearchFormPageBehavior = ReturnType<typeof useSearchFormPage>;
