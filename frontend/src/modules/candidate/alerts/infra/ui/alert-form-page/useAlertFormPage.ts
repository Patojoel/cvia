import { useState } from "react";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";
import { useGetJobSearchOptionsQuery } from "@/modules/candidate/job-searches/infra/api/jobSearchesApi";
import {
  chosenJob,
  chosenTown,
} from "@/modules/candidate/job-searches/models/JobSearch";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  ALERT_CONTRACTS,
  ALERT_LEVELS,
  canAddAlert,
  writtenInitially,
  type AlertContract,
  type AlertLevel,
} from "../../../models/Alert";
import { saveJobAlertAsync } from "../../../usecases/save-job-alert/SaveJobAlertAsync";
import { useGetMyJobAlertsQuery } from "../../api/alertsApi";
import { AlertsFactory } from "../../repo/factory/AlertsFactory";
import { alertsErrorMessage } from "../alertsErrorMessage";

const NONE: string[] = [];

/** UC-103 : créer une alerte (préremplie par une recherche) ou la changer. */
export function useAlertFormPage() {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { alertId } = useParams();
  const [params] = useSearchParams();
  const { formatMessage, language } = useI18n();
  const countryName = useCountryName();

  // 3. État local ; `null` : pas encore touché.
  // Le même id à chaque envoi : un renvoi ne crée pas une deuxième alerte.
  const [newId] = useState(generateUuid);
  const [pickedJob, setPickedJob] = useState<string | null>(null);
  const [writtenJob, setWrittenJob] = useState<string | null>(null);
  const [pickedTown, setPickedTown] = useState<string | null>(null);
  const [writtenTown, setWrittenTown] = useState<string | null>(null);
  const [pickedContract, setContract] = useState<AlertContract | null>(null);
  const [pickedLevel, setLevel] = useState<AlertLevel | null>(null);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Lectures
  const alertsQuery = useGetMyJobAlertsQuery();
  const optionsQuery = useGetJobSearchOptionsQuery({
    language: toUiLanguage(language),
    tailoredCvId: null,
  });
  const data = alertsQuery.data;
  const options = optionsQuery.data;

  // 5. Dérivées
  const alert = data?.alerts.find((found) => found.id === alertId);
  const initial = AlertsFactory.toFormValues(alert, {
    id: newId,
    ...AlertsFactory.prefillFromParams(params),
  });
  const jobs = options?.jobs ?? NONE;
  const towns = options?.towns ?? NONE;
  const writtenJobText = writtenJob ?? writtenInitially(initial.job, jobs);
  const writtenTownText = writtenTown ?? writtenInitially(initial.town, towns);
  const job = chosenJob(writtenJobText, pickedJob ?? initial.job, jobs);
  const town = chosenTown(writtenTownText, pickedTown ?? initial.town, towns);
  const contractType = pickedContract ?? initial.contractType;
  const minLevel = pickedLevel ?? initial.minLevel;
  const country = options?.countryCode
    ? formatMessage({
        id: "jobSearches.form.wholeCountry",
        values: {
          code: options.countryCode,
          country: countryName(options.countryCode),
        },
      })
    : "";

  // 6. Actions
  const submit = async () => {
    setSending(true);
    setError(null);
    const result = await dispatch(
      saveJobAlertAsync({
        id: initial.id,
        job,
        town,
        contractType,
        minLevel,
      }),
    );
    setSending(false);
    if (saveJobAlertAsync.fulfilled.match(result))
      void navigate(candidatePaths.alerts, {
        replace: true,
        state: alertId ? null : { created: true },
      });
    else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: alertsQuery.isLoading || optionsQuery.isLoading,
    isError: alertsQuery.isError || optionsQuery.isError,
    error: alertsQuery.error ?? optionsQuery.error,
    isRetrying: alertsQuery.isFetching || optionsQuery.isFetching,
    retry: () => {
      void alertsQuery.refetch();
      void optionsQuery.refetch();
    },
    isEditing: alertId !== undefined,
    /** Ce qui empêche le formulaire. */
    blocked:
      alertId !== undefined
        ? data && !alert
          ? ("notFound" as const)
          : null
        : options?.hasCv === false
          ? ("noCv" as const)
          : data && !canAddAlert(data)
            ? ("full" as const)
            : null,
    maxAlerts: data?.maxAlerts ?? 0,
    alertsHref: candidatePaths.alerts,
    createCvHref: candidatePaths.cvGuided,
    jobs,
    chosenJobs: writtenJobText.trim() ? NONE : [job],
    pickJob: (choice: string) => {
      setPickedJob(choice);
      setWrittenJob("");
    },
    writtenJob: writtenJobText,
    setWrittenJob,
    townChoices: country ? [...towns, country] : towns,
    chosenTowns: writtenTownText.trim() ? NONE : [town === "" ? country : town],
    pickTown: (choice: string) => {
      setPickedTown(choice === country ? "" : choice);
      setWrittenTown("");
    },
    writtenTown: writtenTownText,
    setWrittenTown,
    contracts: ALERT_CONTRACTS,
    contractType,
    selectContract: (value: string) =>
      setContract(ALERT_CONTRACTS.find((found) => found === value) ?? ""),
    levels: ALERT_LEVELS,
    minLevel,
    selectLevel: (value: unknown) =>
      setLevel(value === "very_close" ? "very_close" : "close"),
    sending,
    canSubmit: job !== "" && !sending,
    errorMessage: error ? alertsErrorMessage(error, formatMessage) : null,
    retrySubmit:
      canRetry(error) && job !== "" ? () => void submit() : undefined,
    submit: () => void submit(),
  };
}

export type AlertFormPageBehavior = ReturnType<typeof useAlertFormPage>;
