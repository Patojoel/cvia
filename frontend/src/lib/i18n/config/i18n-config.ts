import { withFrenchSpacing } from "../french-spacing";
import type { LanguageType, LocaleType } from "../type/LanguageType";

export const SUPPORTED_LANG = {
  en: "en-US",
  fr: "fr-FR",
} as const;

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

export type Messages = Record<string, string>;

/** Les textes d'une langue, téléchargés seulement quand elle sert (premier chargement allégé). */
export const loadMessages = async (locale: LocaleType): Promise<Messages> =>
  locale === SUPPORTED_LANG.en
    ? (await import("../lang/en")).EN_LOCALE_MESSAGE
    : withFrenchSpacing((await import("../lang/fr")).FR_LOCALE_MESSAGE);

/**
 * Changer de langue sans écran vide : l'ancienne reste affichée jusqu'à
 * l'arrivée des textes, et seule la dernière demande s'applique.
 */
export const createLanguageSwitcher = <TMessages>(
  load: (locale: LocaleType) => Promise<TMessages>,
  apply: (locale: LocaleType, messages: TMessages) => void,
) => {
  let latest = 0;
  return async (locale: LocaleType): Promise<void> => {
    const request = ++latest;
    const messages = await load(locale);
    if (request === latest) apply(locale, messages);
  };
};
