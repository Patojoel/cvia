import localForage from "localforage";

import {
  getBrowserLocale,
  isSupportedLocale,
  loadMessages,
  SUPPORTED_LANG,
  type Messages,
} from "@/lib/i18n/config/i18n-config";
import type { LocaleType } from "@/lib/i18n/type/LanguageType";

const LANGUAGE_STORAGE_KEY = "app-language";

const storage = localForage.createInstance({
  name: "cv-ia",
  storeName: "preferences",
});

export interface LoadedLanguage {
  locale: LocaleType;
  messages: Messages;
}

/**
 * Le service worker (`public/push-sw.js`) n'a ni react-intl ni IndexedDB de
 * l'application : la langue lui est laissée dans le Cache Storage.
 */
const shareWithServiceWorker = (locale: LocaleType): void => {
  globalThis.caches
    ?.open("cvia-preferences")
    .then((cache) => cache.put("/cvia-language", new Response(locale)))
    .catch(() => {});
};

export const saveLanguage = (locale: LocaleType): void => {
  shareWithServiceWorker(locale);
  storage.setItem(LANGUAGE_STORAGE_KEY, locale).catch((error: unknown) => {
    if (import.meta.env.DEV) console.error("Unable to save language:", error);
  });
};

const savedLocale = async (): Promise<LocaleType> => {
  try {
    const saved = await storage.getItem(LANGUAGE_STORAGE_KEY);
    if (isSupportedLocale(saved)) return saved;
  } catch (error: unknown) {
    if (import.meta.env.DEV)
      console.error("Unable to restore language:", error);
  }
  return getBrowserLocale();
};

/** La langue choisie et ses textes, avant le premier affichage ; à défaut, l'autre. */
export const loadInitialLanguage = async (): Promise<LoadedLanguage> => {
  const locale = await savedLocale();
  shareWithServiceWorker(locale);
  try {
    return { locale, messages: await loadMessages(locale) };
  } catch {
    const other =
      locale === SUPPORTED_LANG.fr ? SUPPORTED_LANG.en : SUPPORTED_LANG.fr;
    return { locale: other, messages: await loadMessages(other) };
  }
};
