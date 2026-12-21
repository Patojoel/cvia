import type { UiLanguage } from "./UiLanguage";

/** Compte connecté (`GET /me`). */
export interface SessionUser {
  id: string;
  countryCode: string;
  uiLanguage: UiLanguage;
  phoneNumber: string | null;
  email: string | null;
  /** `false` tant que le lien envoyé à l'adresse n'a pas été ouvert (UC-008, UC-009). */
  emailVerified: boolean;
  hasGoogleSignIn: boolean;
}
