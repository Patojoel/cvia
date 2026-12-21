import { useContext } from "react";

import { LocaleContext } from "../context/LocaleContext";

export function useLanguage() {
  const context = useContext(LocaleContext);

  if (!context) {
    throw new Error("useLanguage must be used inside LanguageProvider");
  }

  return context;
}
