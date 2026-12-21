import type { ErrorState } from "@/shared/errors/getErrorState";

/** UC-008 A2 : longueur maximale d'une adresse e-mail. */
export const EMAIL_MAX_LENGTH = 254;

const EMAIL_SHAPE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/** Adresse telle que l'API la garde : sans espaces autour, en minuscules. */
export const normalizeEmail = (value: string): string =>
  value.trim().toLowerCase();

/** Forme simple ; l'API reste juge (`EMAIL_INVALID`, 400). */
export const isValidEmail = (value: string): boolean => {
  const email = normalizeEmail(value);
  return email.length <= EMAIL_MAX_LENGTH && EMAIL_SHAPE.test(email);
};

/**
 * UC-009 : réseau ou service en panne, le lien n'a pas été consommé et l'on
 * peut réessayer. Un lien échu ou déjà utilisé ne se réessaie pas.
 */
export const canRetryEmailConfirmation = (error: ErrorState | null): boolean =>
  !!error && ["network", "server", "rateLimited"].includes(error.kind);
