/** Un pack de crédits du pays du compte (UC-022). */
export interface CreditPack {
  id: string;
  /** Nom du pack, déjà dans la langue du compte. */
  name: string;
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

/** Le prix d'un crédit dans ce pack, dans l'unité de la devise : un grand pack revient moins cher. */
export const pricePerCredit = (pack: CreditPack, currency: string): number =>
  priceInMajorUnits(pack.priceMinor / pack.credits, currency);

/** Ce qu'un pack permet de faire, au choix : des CV adaptés, ou des recherches d'offres. */
export interface PackUses {
  tailoredCvs: number;
  jobSearches: number;
}

export const packUsesOf = (
  credits: number,
  costs: { tailoredCv: number; jobSearch: number },
): PackUses => ({
  tailoredCvs: Math.floor(credits / costs.tailoredCv),
  jobSearches: Math.floor(credits / costs.jobSearch),
});

/** La taille du dessin de pièces : le plus petit pack du pays, le plus grand, ou entre les deux. */
export type PackSize = "small" | "medium" | "large";

export const packSizeOf = (
  pack: CreditPack,
  packs: readonly CreditPack[],
): PackSize => {
  const amounts = packs.map(({ credits }) => credits);
  if (pack.credits === Math.min(...amounts)) return "small";
  return pack.credits === Math.max(...amounts) ? "large" : "medium";
};
