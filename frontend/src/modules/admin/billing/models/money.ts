/** Décimales de la devise selon ISO 4217 (XAF : 0, EUR : 2). */
const fractionDigitsOf = (currency: string): number =>
  new Intl.NumberFormat("en", {
    style: "currency",
    currency,
  }).resolvedOptions().maximumFractionDigits ?? 2;

export const toMajorUnits = (minor: number, currency: string): number =>
  minor / 10 ** fractionDigitsOf(currency);

/**
 * Décimales d'un coût en dollars : deux au moins, et deux chiffres utiles sous
 * 1 USD (0,60 ; 0,012 ; 0,00018), pour ne pas écrire « 0,00 » un vrai coût.
 */
export const usdFractionDigits = (amount: number): number =>
  amount > 0 && amount < 1 ? 1 - Math.floor(Math.log10(amount)) : 2;

/**
 * La saisie de l'admin (« 2 500 », « 4,99 ») en plus petite unité de la devise ;
 * `null` si ce n'est pas un montant que la devise sait écrire.
 */
export function parseMinorUnits(text: string, currency: string): number | null {
  const compact = text.replace(/\s/g, "").replace(",", ".");
  const digits = fractionDigitsOf(currency);
  const match = /^(\d+)(?:\.(\d+))?$/.exec(compact);
  if (!match || (match[2]?.length ?? 0) > digits) return null;
  const minor = Math.round(Number(compact) * 10 ** digits);
  return Number.isSafeInteger(minor) ? minor : null;
}
