import { useState, type FormEvent } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useListCountriesQuery } from "@/modules/auth/infra/api/authApi";
import type { Country } from "@/modules/auth/models/Country";
import {
  pickOtpChannel,
  toOtpChannel,
  type OtpChannel,
} from "@/modules/auth/models/OtpChannel";
import {
  isValidNationalNumber,
  nationalDigits,
} from "@/modules/auth/models/phoneNumber";
import { requestPhoneNumberCodeAsync } from "@/modules/auth/usecases/request-phone-number-code/RequestPhoneNumberCodeAsync";
import { canRetryNow } from "@/modules/auth/models/retrySend";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Le code parti : la suite de la feuille le saisit. */
export interface SentCode {
  country: Country;
  nationalNumber: string;
  channel: OtpChannel;
  resendAfterSeconds: number;
}

/** UC-012, 1re étape : pays, numéro et canal, puis envoi du code (R2). */
export function useNumberStep(onSent: (sent: SentCode) => void) {
  const dispatch = useAppDispatch();
  const countryName = useCountryName();
  const countriesQuery = useListCountriesQuery();
  const countries = countriesQuery.data ?? [];
  const [countryCode, setCountryCode] = useState("");
  const [phone, setPhone] = useState("");
  const [channel, setChannel] = useState<OtpChannel>("whatsapp");
  const [triedOnce, setTriedOnce] = useState(false);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  const country = countries.find((c) => c.code === countryCode) ?? countries[0];
  const channels = country?.otpChannels ?? [];
  const activeChannel = pickOtpChannel(channels, channel);
  const phoneValid = !!country && isValidNationalNumber(country, phone);

  const send = async () => {
    setTriedOnce(true);
    setError(null);
    if (!country || !phoneValid) return;

    setPending(true);
    const result = await dispatch(
      requestPhoneNumberCodeAsync({
        countryCode: country.code,
        nationalNumber: phone,
        channel: activeChannel,
      }),
    );
    setPending(false);
    if (requestPhoneNumberCodeAsync.fulfilled.match(result)) {
      onSent({
        country,
        nationalNumber: nationalDigits(phone),
        channel: result.payload.channel,
        resendAfterSeconds: result.payload.resendAfterSeconds,
      });
    } else {
      setError(result.payload ?? { kind: "unknown" });
    }
  };

  return {
    countriesFailed: countriesQuery.isError,
    retryCountries: () => void countriesQuery.refetch(),
    isRetryingCountries: countriesQuery.isFetching,
    countries,
    country,
    countryName,
    selectCountry: (value: unknown) => {
      if (typeof value === "string") setCountryCode(value);
    },
    phone,
    setPhone,
    phoneInvalid: triedOnce && !phoneValid,
    channels,
    activeChannel,
    whatsappOnly: channels.length === 1 && activeChannel === "whatsapp",
    selectChannel: (value: unknown) => setChannel(toOtpChannel(value)),
    pending,
    error,
    retry: canRetryNow(error) && phoneValid ? () => void send() : undefined,
    submit: (event: FormEvent) => {
      event.preventDefault();
      void send();
    },
  };
}

export type NumberStepBehavior = ReturnType<typeof useNumberStep>;
