import type { UiLanguage } from "../../models/UiLanguage";

/** Les jetons restent dans des cookies HttpOnly : le corps n'en contient aucun. */
export interface VerifyOtpResponse {
  userId: string;
  uiLanguage: UiLanguage;
  accessTokenExpiresAt: string;
}
