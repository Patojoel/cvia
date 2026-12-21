import type { UiLanguage } from "../../models/UiLanguage";

/** UC-007a : la langue choisie sur le profil devient celle du compte. */
export interface ChangeUiLanguageCommand {
  uiLanguage: UiLanguage;
}
