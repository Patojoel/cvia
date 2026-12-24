import { EN_LOCALE_MESSAGE } from "../lang/en";
import { FR_LOCALE_MESSAGE } from "../lang/fr";
import { withFrenchSpacing } from "../french-spacing";
import type { LanguageType, LocaleType } from "../type/LanguageType";

export const SUPPORTED_LANG = {
  en: "en-US",
  fr: "fr-FR",
} as const;

export const LOCALE_MESSAGES: Record<LocaleType, Record<string, string>> = {
  [SUPPORTED_LANG.en]: EN_LOCALE_MESSAGE,
  [SUPPORTED_LANG.fr]: withFrenchSpacing(FR_LOCALE_MESSAGE),
};

export const DEFAULT_LOCALE: LocaleType = SUPPORTED_LANG.fr;

export const getLocaleFromLanguage = (language: LanguageType): LocaleType =>
  language === "Fr" ? SUPPORTED_LANG.fr : SUPPORTED_LANG.en;

export const getLanguageFromLocale = (locale: LocaleType): LanguageType =>
  locale === SUPPORTED_LANG.fr ? "Fr" : "En";

export const isSupportedLocale = (value: unknown): value is LocaleType =>
  value === SUPPORTED_LANG.fr || value === SUPPORTED_LANG.en;

/**
 * Langue de départ, sans choix enregistré : celle du téléphone si c'est
 * l'anglais (Afrique anglophone), sinon le français.
 */
export const getBrowserLocale = (): LocaleType =>
  typeof navigator !== "undefined" &&
  navigator.language.toLowerCase().startsWith("en")
    ? SUPPORTED_LANG.en
    : DEFAULT_LOCALE;
