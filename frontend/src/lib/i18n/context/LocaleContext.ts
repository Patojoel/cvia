import { createContext } from "react";

import type { LanguageType, LocaleType } from "../type/LanguageType";

export interface LocaleContextType {
  locale: LocaleType;
  language: LanguageType;
  setLanguage: (language: LanguageType) => void;
}

export const LocaleContext = createContext<LocaleContextType | undefined>(
  undefined,
);
