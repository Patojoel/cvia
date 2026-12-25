import {
  useCallback,
  useEffect,
  useMemo,
  useState,
  type PropsWithChildren,
} from "react";
import { IntlProvider } from "react-intl";

import {
  createLanguageSwitcher,
  DEFAULT_LOCALE,
  getLanguageFromLocale,
  getLocaleFromLanguage,
  loadMessages,
} from "@/lib/i18n/config/i18n-config";
import { LocaleContext } from "@/lib/i18n/context/LocaleContext";
import type { LanguageType } from "@/lib/i18n/type/LanguageType";

import { saveLanguage, type LoadedLanguage } from "./languageStorage";

interface LanguageProviderProps extends PropsWithChildren {
  /** Chargée avant le premier rendu : le visuel de `index.html` reste jusque-là. */
  initial: LoadedLanguage;
}

export function LanguageProvider({ initial, children }: LanguageProviderProps) {
  const [{ locale, messages }, setLoaded] = useState(initial);
  const [switchTo] = useState(() =>
    createLanguageSwitcher(loadMessages, (next, texts) => {
      setLoaded({ locale: next, messages: texts });
      saveLanguage(next);
    }),
  );

  const setLanguage = useCallback(
    (language: LanguageType) => {
      switchTo(getLocaleFromLanguage(language)).catch((error: unknown) => {
        // Textes non téléchargés : la langue actuelle reste.
        if (import.meta.env.DEV)
          console.error("Unable to load language:", error);
      });
    },
    [switchTo],
  );

  // Synchronise le document HTML (lecteurs d'écran, césure).
  useEffect(() => {
    document.documentElement.lang = locale.slice(0, 2);
  }, [locale]);

  const contextValue = useMemo(
    () => ({ locale, language: getLanguageFromLocale(locale), setLanguage }),
    [locale, setLanguage],
  );

  return (
    <LocaleContext.Provider value={contextValue}>
      <IntlProvider
        locale={locale}
        defaultLocale={DEFAULT_LOCALE}
        messages={messages}
        onError={(error) => {
          if (import.meta.env.DEV) console.error("[React Intl]", error);
        }}
      >
        {children}
      </IntlProvider>
    </LocaleContext.Provider>
  );
}
