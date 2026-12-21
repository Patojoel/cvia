import { isValidReferralCode } from "../../models/referralCode";
import type { UiLanguage } from "../../models/UiLanguage";

const KEYS = {
  welcomeDone: "cv-ia:welcome-done",
  referralCode: "cv-ia:referral-code",
  pendingLogOut: "cv-ia:pending-logout",
  signedIn: "cv-ia:signed-in",
  pendingUiLanguage: "cv-ia:pending-ui-language",
} as const;

const read = (key: string): string | null => {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
};

const write = (key: string, value: string | null): void => {
  try {
    if (value === null) localStorage.removeItem(key);
    else localStorage.setItem(key, value);
  } catch {
    // Stockage indisponible (navigation privée) : rien à garder.
  }
};

/**
 * Petites préférences de connexion gardées sur le téléphone. Aucune donnée
 * de session : les jetons restent dans des cookies HttpOnly.
 */
export const authLocalStorage = {
  /** UC-001 : la présentation n'apparaît qu'au premier lancement. */
  isWelcomeDone: (): boolean => read(KEYS.welcomeDone) === "1",
  setWelcomeDone: (): void => write(KEYS.welcomeDone, "1"),

  /** UC-001 R8 : le code d'un lien de parrainage est retenu jusqu'à l'inscription. */
  getReferralCode: (): string | null => {
    const value = read(KEYS.referralCode);
    return value && isValidReferralCode(value) ? value : null;
  },
  rememberReferralCode: (value: string): void => {
    if (isValidReferralCode(value)) write(KEYS.referralCode, value);
  },
  forgetReferralCode: (): void => write(KEYS.referralCode, null),

  /**
   * Indice « une session a été ouverte sur ce téléphone » (aucun jeton : ils
   * sont en cookies HttpOnly). Sans lui, inutile d'interroger l'API : un
   * visiteur n'envoie aucune requête vouée au 401.
   */
  mayBeSignedIn: (): boolean => read(KEYS.signedIn) === "1",
  setSignedIn: (signedIn: boolean): void =>
    write(KEYS.signedIn, signedIn ? "1" : null),

  hasPendingLogOut: (): boolean => read(KEYS.pendingLogOut) === "1",
  setPendingLogOut: (pending: boolean): void =>
    write(KEYS.pendingLogOut, pending ? "1" : null),

  /** UC-007a R7 : changement de langue pas encore reçu par l'API (la dernière valeur seulement). */
  getPendingUiLanguage: (): UiLanguage | null => {
    const value = read(KEYS.pendingUiLanguage);
    return value === "fr" || value === "en" ? value : null;
  },
  setPendingUiLanguage: (language: UiLanguage | null): void =>
    write(KEYS.pendingUiLanguage, language),
};
