import { useEffect, useState, type FormEvent } from "react";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { pickOtpChannel, type OtpChannel } from "../../../../models/OtpChannel";
import { isValidReferralCode } from "../../../../models/referralCode";
import {
  canSendCode,
  canStartGoogle,
  signInProblems,
} from "../../../../models/signInForm";
import { authLocalStorage } from "../../../storage/authLocalStorage";
import { isKnownAuthCode } from "../../authErrorMessage";
import type { AuthFlowBehavior } from "../useAuthFlow";

/**
 * E02 : pays, numéro, canal, accord et code parrain. Les erreurs du numéro et
 * de l'accord s'affichent après un premier essai ; celle du code parrain dès
 * la saisie.
 */
export function usePhoneForm(flow: AuthFlowBehavior) {
  const countryName = useCountryName();
  const [countryCode, setCountryCode] = useState(flow.country?.code ?? "");
  const [phone, setPhone] = useState(flow.phone);
  const [channel, setChannel] = useState<OtpChannel>(flow.channel);
  const [consent, setConsent] = useState(false);
  const [referralCode, setReferralCode] = useState(
    authLocalStorage.getReferralCode() ?? "",
  );
  /** Ce que le candidat a tenté : Google ne demande pas de numéro, il ne signale donc que l'accord. */
  const [tried, setTried] = useState<"code" | "google" | null>(null);
  const [pending, setPending] = useState(false);
  const [isOpeningGoogle, setIsOpeningGoogle] = useState(false);
  const [serverError, setServerError] = useState<ErrorState | null>(
    isKnownAuthCode(flow.redirectError)
      ? { kind: "business", code: flow.redirectError }
      : null,
  );

  const country =
    flow.countries.find((c) => c.code === countryCode) ?? flow.country;
  const channels = country?.otpChannels ?? [];
  const activeChannel = pickOtpChannel(channels, channel);
  const problems = signInProblems({
    country,
    nationalNumber: phone,
    consent,
    referralCode,
  });

  /** Le code parrain saisi à la main est retenu comme celui d'un lien (UC-001 R8). */
  const keepReferralCode = () => {
    if (referralCode && isValidReferralCode(referralCode)) {
      authLocalStorage.rememberReferralCode(referralCode);
    }
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setTried("code");
    setServerError(null);
    if (!country || !canSendCode(problems)) return;

    keepReferralCode();
    setPending(true);
    const error = await flow.sendCode({
      countryCode: country.code,
      nationalNumber: phone,
      channel: activeChannel,
    });
    setPending(false);
    setServerError(error);
  };

  // « Retour » depuis Google peut rendre cette page telle qu'elle était : le bouton redevient libre.
  useEffect(() => {
    const free = () => setIsOpeningGoogle(false);
    window.addEventListener("pageshow", free);
    return () => window.removeEventListener("pageshow", free);
  }, []);

  const startGoogle = () => {
    setTried("google");
    if (!country || !canStartGoogle(problems)) return;
    keepReferralCode();
    setIsOpeningGoogle(true);
    flow.startGoogle(country.code);
  };

  return {
    countriesFailed: flow.countriesQuery.isError,
    retryCountries: () => void flow.countriesQuery.refetch(),
    countries: flow.countries,
    country,
    countryName,
    selectCountry: (value: unknown) => {
      if (typeof value === "string") setCountryCode(value);
    },
    phone,
    setPhone,
    channels,
    activeChannel,
    selectChannel: (value: unknown) =>
      setChannel(value === "whatsapp" ? "whatsapp" : "sms"),
    consent,
    setConsent: (checked: boolean) => setConsent(checked),
    referralCode,
    setReferralCode: (value: string) => setReferralCode(value.trim()),
    /** Erreurs à afficher, champ par champ. */
    shown: {
      phone: tried === "code" && problems.phone,
      consent: tried !== null && problems.consent,
      referralCode: problems.referralCode,
    },
    pending,
    isOpeningGoogle,
    serverError,
    submit,
    startGoogle,
  };
}

export type PhoneFormBehavior = ReturnType<typeof usePhoneForm>;
