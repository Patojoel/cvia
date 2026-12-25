import { useAppDispatch } from "@/app/store/hooks";

import {
  parseUsdRate,
  parseWelcomeBonus,
  type CountrySettings,
} from "../../../models/CountrySettings";
import { toMajorUnits } from "../../../models/money";
import { setDefaultLanguageAsync } from "../../../usecases/set-default-language/SetDefaultLanguageAsync";
import { setUsdRateAsync } from "../../../usecases/set-usd-rate/SetUsdRateAsync";
import { setWelcomeBonusAsync } from "../../../usecases/set-welcome-bonus/SetWelcomeBonusAsync";
import { useSettingForm } from "./useSettingForm";

/** UC-081 : les trois réglages d'un pays, chacun avec sa version. */
export function useCountrySettingsForms(country: CountrySettings) {
  const dispatch = useAppDispatch();
  const { code, currency } = country;

  const bonus = useSettingForm(
    String(country.welcomeBonusCredits ?? ""),
    parseWelcomeBonus,
    (credits) =>
      dispatch(
        setWelcomeBonusAsync({
          countryCode: code,
          credits,
          version: country.billingVersion ?? 0,
        }),
      ).unwrap(),
  );

  const language = useSettingForm(
    country.defaultLanguage,
    (text) => (text === "en" ? "en" : "fr"),
    (value: "fr" | "en") =>
      dispatch(
        setDefaultLanguageAsync({
          countryCode: code,
          language: value,
          version: country.languageVersion,
        }),
      ).unwrap(),
  );

  const rate = useSettingForm(
    country.minorPerUsd !== null && currency
      ? String(toMajorUnits(country.minorPerUsd, currency))
      : "",
    (text) => parseUsdRate(text, currency ?? "XAF"),
    (minorPerUsd) =>
      dispatch(
        setUsdRateAsync({
          currency: currency ?? "",
          minorPerUsd,
          version: country.rateVersion,
        }),
      ).unwrap(),
  );

  return { bonus, language, rate };
}

export type CountrySettingsFormsBehavior = ReturnType<
  typeof useCountrySettingsForms
>;
