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

/** UC-012 R13 : un compte sans numéro (compte Google) peut en ajouter un. */
export const mayAddPhoneNumber = (me: SessionUser | undefined): boolean =>
  !!me && !me.phoneNumber;

/** UC-008 : une adresse est enregistrée, mais son lien n'a pas encore été ouvert. */
export const isEmailPending = (me: SessionUser | undefined): boolean =>
  !!me?.email && !me.emailVerified;

/** UC-008 A5 : l'adresse en attente, proposée pour renvoyer le lien. */
export const pendingEmailOf = (me: SessionUser | undefined): string | null =>
  me && !me.emailVerified ? me.email : null;

/** Ajouter ou changer l'adresse tant qu'elle n'est pas confirmée (UC-009 : ensuite, figée). */
export const mayChangeEmail = (me: SessionUser | undefined): boolean =>
  !!me && !me.emailVerified;
