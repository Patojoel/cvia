import { parseMinorUnits } from "./money";

export type CountryLanguage = "fr" | "en";

/** Les réglages d'un pays (UC-081), chacun avec sa version. */
export interface CountrySettings {
  code: string;
  isActive: boolean;
  defaultLanguage: CountryLanguage;
  languageVersion: number;
  currency: string | null;
  welcomeBonusCredits: number | null;
  billingVersion: number | null;
  minorPerUsd: number | null;
  rateVersion: number;
}

export interface PaymentMethodSetting {
  method: string;
  provider: string;
  isOpen: boolean;
}

export interface CountryPaymentMethods {
  version: number;
  methods: PaymentMethodSetting[];
}

export const WELCOME_BONUS_MAX = 20;
const MAX_MINOR_PER_USD = 1_000_000_000;

/** UC-081 R1 : de 0 à 20 crédits de bienvenue. */
export function parseWelcomeBonus(text: string): number | null {
  if (!/^\d+$/.test(text.trim())) return null;
  const value = Number(text.trim());
  return value <= WELCOME_BONUS_MAX ? value : null;
}

/** Combien vaut 1 USD dans la devise, en plus petite unité. */
export function parseUsdRate(text: string, currency: string): number | null {
  const minor = parseMinorUnits(text, currency);
  return minor !== null && minor >= 1 && minor <= MAX_MINOR_PER_USD
    ? minor
    : null;
}

/** Le pays choisi, sinon celui de l'admin, sinon le premier. */
export const selectCountry = (
  countries: readonly CountrySettings[],
  chosen: string | null,
  own: string | undefined,
): CountrySettings | undefined =>
  countries.find((c) => c.code === chosen) ??
  countries.find((c) => c.code === own) ??
  countries[0];
