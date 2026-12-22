import {
  useCallback,
  useEffect,
  useMemo,
  useState,
  type PropsWithChildren,
  type ReactNode,
} from "react";
import localForage from "localforage";
import { IntlProvider } from "react-intl";

import {
  DEFAULT_LOCALE,
  LOCALE_MESSAGES,
  getBrowserLocale,
  getLanguageFromLocale,
  getLocaleFromLanguage,
  isSupportedLocale,
} from "@/lib/i18n/config/i18n-config";
import { LocaleContext } from "@/lib/i18n/context/LocaleContext";
import type { LanguageType, LocaleType } from "@/lib/i18n/type/LanguageType";

const LANGUAGE_STORAGE_KEY = "app-language";

const languageStorage = localForage.createInstance({
  name: "cv-ia",
  storeName: "preferences",
});

interface LanguageProviderProps extends PropsWithChildren {
  loading?: ReactNode;
}

export function LanguageProvider({
  children,
  loading = null,
}: LanguageProviderProps) {
  const [locale, setLocale] = useState<LocaleType>(getBrowserLocale);
  const [isInitialized, setIsInitialized] = useState(false);

  // Restaure la langue choisie.
  useEffect(() => {
    let isMounted = true;

    languageStorage
      .getItem<LocaleType>(LANGUAGE_STORAGE_KEY)
      .then((savedLocale) => {
        if (isMounted && isSupportedLocale(savedLocale)) setLocale(savedLocale);
      })
      .catch((error: unknown) => {
        if (import.meta.env.DEV)
          console.error("Unable to restore language:", error);
      })
      .finally(() => {
        if (isMounted) setIsInitialized(true);
      });

    return () => {
      isMounted = false;
    };
  }, []);

  const setLanguage = useCallback((language: LanguageType) => {
    const nextLocale = getLocaleFromLanguage(language);

    setLocale(nextLocale);

    languageStorage
      .setItem(LANGUAGE_STORAGE_KEY, nextLocale)
      .catch((error: unknown) => {
        if (import.meta.env.DEV)
          console.error("Unable to save language:", error);
      });
  }, []);

  // Synchronise le document HTML (lecteurs d'écran, césure).
  useEffect(() => {
    document.documentElement.lang = locale.slice(0, 2);
  }, [locale]);

  const contextValue = useMemo(
    () => ({ locale, language: getLanguageFromLocale(locale), setLanguage }),
    [locale, setLanguage],
  );

  if (!isInitialized) {
    return <>{loading}</>;
  }

  return (
    <LocaleContext.Provider value={contextValue}>
      <IntlProvider
        locale={locale}
        defaultLocale={DEFAULT_LOCALE}
        messages={LOCALE_MESSAGES[locale]}
        onError={(error) => {
          if (import.meta.env.DEV) console.error("[React Intl]", error);
        }}
      >
        {children}
      </IntlProvider>
    </LocaleContext.Provider>
  );
}
