import type { Country } from "./Country";
import { pickOtpChannel, type OtpChannel } from "./OtpChannel";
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
  /** UC-072 : le rôle admin propose l'espace d'administration. */
  isAdmin: boolean;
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

/**
 * UC-010 R1, R2 : comment le compte confirme sa suppression. Avec un numéro,
 * par un code ; sans numéro, en repassant par Google.
 */
export const deletionConfirmation = (
  me: SessionUser | undefined,
): "code" | "google" | null => {
  if (!me) return null;
  if (me.phoneNumber) return "code";
  return me.hasGoogleSignIn ? "google" : null;
};

/** UC-111 : le canal du code de suppression, celui du pays du compte. */
export const deletionCodeChannel = (
  me: SessionUser | undefined,
  countries: readonly Country[] | undefined,
): OtpChannel =>
  pickOtpChannel(
    countries?.find((c) => c.code === me?.countryCode)?.otpChannels ?? [],
    "whatsapp",
  );

/** UC-013 : un compte sans compte Google lié peut en lier un. */
export const mayLinkGoogle = (me: SessionUser | undefined): boolean =>
  !!me && !me.hasGoogleSignIn;

/** UC-007b R1 : seuls les pays ouverts, autres que celui du compte, se proposent. */
export const otherOpenCountries = <T extends { code: string }>(
  countries: readonly T[] | undefined,
  me: SessionUser | undefined,
): T[] =>
  me && countries ? countries.filter((c) => c.code !== me.countryCode) : [];
