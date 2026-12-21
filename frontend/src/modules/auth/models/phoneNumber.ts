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
