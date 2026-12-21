import type { UiLanguage } from "./UiLanguage";

/** Compte connecté (`GET /me`). */
export interface SessionUser {
  id: string;
  countryCode: string;
  uiLanguage: UiLanguage;
  phoneNumber: string | null;
  email: string | null;
  hasGoogleSignIn: boolean;
}
