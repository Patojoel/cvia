import { useNavigate, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CANDIDATE_ROUTES } from "@/modules/candidate/routes/candidateRoutes";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { TERMS_VERSION } from "../../../models/consent";
import type { OtpChannel } from "../../../models/OtpChannel";
import { toE164 } from "../../../models/phoneNumber";
import { fromUiLanguage, toUiLanguage } from "../../../models/UiLanguage";
import { requestOtpAsync } from "../../../usecases/request-otp/RequestOtpAsync";
import { verifyOtpAsync } from "../../../usecases/verify-otp/VerifyOtpAsync";
import { useListCountriesQuery } from "../../api/authApi";
import { googleStartUrl } from "../../repo/api-routes/google-start-url";
import {
  AuthFactory,
  type PhoneFormValues,
} from "../../repo/factory/AuthFactory";
import { authLocalStorage } from "../../storage/authLocalStorage";

export type AuthStep = "welcome" | "phone" | "otp";

const STEPS: readonly AuthStep[] = ["welcome", "phone", "otp"];
const DEFAULT_RESEND_SECONDS = 60;

const failure = (payload: ErrorState | undefined): ErrorState =>
  payload ?? { kind: "unknown" };

/**
 * Parcours de connexion. L'étape, le pays, le numéro et le canal vivent dans
 * l'URL (`?step=`) : « Retour » du téléphone revient à l'étape précédente.
 * Les jetons ne passent jamais par ici : l'API pose des cookies HttpOnly.
 */
export function useAuthFlow() {
  const [params, setParams] = useSearchParams();
  const navigate = useNavigate();
  const dispatch = useAppDispatch();
  const { language, setLanguage } = useI18n();
  const countriesQuery = useListCountriesQuery();
  const countries = countriesQuery.data ?? [];

  /** Refus revenu d'une redirection (connexion Google) : affiché sur l'écran du numéro. */
  const redirectError = params.get("error");
  const firstStep: AuthStep =
    redirectError || authLocalStorage.isWelcomeDone() ? "phone" : "welcome";
  const raw = params.get("step");
  const step: AuthStep = STEPS.includes(raw as AuthStep)
    ? (raw as AuthStep)
    : firstStep;
  const country =
    countries.find((c) => c.code === params.get("country")) ?? countries[0];
  const phone = params.get("phone") ?? "";
  const channel: OtpChannel =
    params.get("channel") === "whatsapp" ? "whatsapp" : "sms";
  const resendAfterSeconds =
    Number(params.get("resendAfter")) || DEFAULT_RESEND_SECONDS;
  const goTo = (next: AuthStep, extra: Record<string, string> = {}) => {
    const nextParams = new URLSearchParams(params);
    nextParams.delete("error");
    nextParams.set("step", next);
    for (const [key, value] of Object.entries(extra))
      nextParams.set(key, value);
    setParams(nextParams);
  };

  const requestCode = async (values: PhoneFormValues) => {
    const command = AuthFactory.toRequestOtpCommand(
      values,
      toUiLanguage(language),
      TERMS_VERSION,
    );
    const result = await dispatch(requestOtpAsync(command));
    return requestOtpAsync.fulfilled.match(result)
      ? { ok: true as const, response: result.payload, command }
      : { ok: false as const, error: failure(result.payload) };
  };

  return {
    step,
    countries,
    countriesQuery,
    country,
    phone,
    channel,
    resendAfterSeconds,
    redirectError,
    goTo,
    /** Étape précédente, ou rien sur le premier écran. */
    back:
      step === "otp"
        ? () => goTo("phone")
        : step === "phone" && firstStep === "welcome"
          ? () => goTo("welcome")
          : undefined,
    /** UC-001 : fin de la présentation, qui ne reviendra plus sur ce téléphone. */
    start: () => {
      authLocalStorage.setWelcomeDone();
      goTo("phone");
    },
    /** UC-002 : envoie le code, puis passe à sa saisie. Rend le refus éventuel. */
    sendCode: async (values: PhoneFormValues): Promise<ErrorState | null> => {
      const sent = await requestCode(values);
      if (!sent.ok) return sent.error;
      goTo("otp", {
        country: sent.command.countryCode,
        phone: sent.command.nationalNumber,
        channel: sent.command.channel,
        resendAfter: String(sent.response.resendAfterSeconds),
      });
      return null;
    },
    /** Renvoi d'un code au même numéro, sans changer d'écran. */
    resend: async () => {
      if (!country)
        return { ok: false as const, error: { kind: "unknown" } as ErrorState };
      return requestCode({
        countryCode: country.code,
        nationalNumber: phone,
        channel,
      });
    },
    /** UC-003 : vérifie le code ; en cas de succès, ouvre l'espace dans la langue du compte. */
    verify: async (code: string): Promise<ErrorState | null> => {
      if (!country) return { kind: "unknown" };
      const result = await dispatch(
        verifyOtpAsync({
          phoneNumber: toE164(country, phone),
          code,
          referralCode: authLocalStorage.getReferralCode() ?? undefined,
        }),
      );
      if (!verifyOtpAsync.fulfilled.match(result))
        return failure(result.payload);

      authLocalStorage.setSignedIn(true);
      authLocalStorage.forgetReferralCode();
      authLocalStorage.setWelcomeDone();
      setLanguage(fromUiLanguage(result.payload.uiLanguage));
      navigate(CANDIDATE_ROUTES.base, { replace: true });
      return null;
    },
    /** UC-004 : navigation vers Google (pas un appel `fetch`). */
    startGoogle: (countryCode: string) => {
      authLocalStorage.setWelcomeDone();
      // Le retour de Google arrive sur /app : sa garde vérifiera la session.
      authLocalStorage.setSignedIn(true);
      window.location.assign(
        googleStartUrl({
          countryCode,
          uiLanguage: toUiLanguage(language),
          termsVersion: TERMS_VERSION,
          referralCode: authLocalStorage.getReferralCode(),
        }),
      );
    },
  };
}

export type AuthFlow = ReturnType<typeof useAuthFlow>;
