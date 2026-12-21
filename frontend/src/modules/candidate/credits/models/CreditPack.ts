/** Code d'un pack, traduit à l'écran ; `other` pour un code que ce front ne connaît pas encore. */
export type CreditPackCode = "discovery" | "standard" | "pro" | "other";

/** Un pack de crédits du pays du compte (UC-022). */
export interface CreditPack {
  id: string;
  code: CreditPackCode;
  credits: number;
  /** Prix dans la plus petite unité de la devise (XAF : 2 500 FCFA = 2500). */
  priceMinor: number;
  /** Le pack « le plus choisi » (au plus un par pays, R3). */
  isFeatured: boolean;
}

/** Les packs du pays, dans l'ordre fixé pour ce pays (R4). */
export interface CreditPacks {
  /** Devise ISO 4217 des prix ; `null` si la recharge n'est pas ouverte (R6). */
  currency: string | null;
  packs: CreditPack[];
}

export const NO_PACKS: CreditPacks = { currency: null, packs: [] };

/** Décimales de la devise selon ISO 4217 (XAF : 0, EUR : 2), par `Intl`. */
const fractionDigitsOf = (currency: string): number =>
  new Intl.NumberFormat("en", {
    style: "currency",
    currency,
  }).resolvedOptions().maximumFractionDigits ?? 2;

/** R2 : le prix dans l'unité de la devise, prêt pour `formatNumber`. */
export const priceInMajorUnits = (
  priceMinor: number,
  currency: string,
): number => priceMinor / 10 ** fractionDigitsOf(currency);

/** R6 : la recharge est ouverte dans le pays du compte. */
export const isTopUpOpen = (packs: CreditPacks): boolean =>
  packs.currency !== null && packs.packs.length > 0;

/** UC-023 : « Recharger » mène au pack mis en avant, sinon au premier du pays. */
export const packToSuggest = (packs: CreditPacks): CreditPack | undefined =>
  isTopUpOpen(packs)
    ? (packs.packs.find((pack) => pack.isFeatured) ?? packs.packs[0])
    : undefined;
