import type { Country } from "./Country";

/** Chiffres seuls du numéro national saisi (espaces et tirets retirés). */
export const nationalDigits = (value: string): string =>
  value.replace(/\D/g, "");

export const isValidNationalNumber = (
  country: Country,
  value: string,
): boolean => nationalDigits(value).length === country.nationalNumberLength;

/** Numéro au format international E.164 : `+237612345678`. */
export const toE164 = (country: Country, nationalNumber: string): string =>
  `${country.dialCode}${nationalDigits(nationalNumber)}`;

/**
 * Numéro affiché par paires (`+237 6 12 34 56 78`), en espaces insécables :
 * il ne se coupe jamais en fin de ligne.
 */
export const displayPhoneNumber = (
  dialCode: string,
  nationalNumber: string,
): string =>
  `${dialCode} ${nationalNumber.replace(/(\d{1,2})(?=(\d{2})+$)/g, "$1 ")}`
    .trim()
    .replace(/ /g, "\u00a0");
