import type { LanguageType } from "@/lib/i18n/type/LanguageType";

/** Langue de l'interface, telle que l'API la connaît. */
export type UiLanguage = "fr" | "en";

export const toUiLanguage = (language: LanguageType): UiLanguage =>
  language === "En" ? "en" : "fr";

export const fromUiLanguage = (language: UiLanguage): LanguageType =>
  language === "en" ? "En" : "Fr";
