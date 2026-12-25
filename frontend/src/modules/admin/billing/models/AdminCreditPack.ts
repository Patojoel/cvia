import { parseMinorUnits, toMajorUnits } from "./money";

/** Un pack vu par l'admin : ses deux noms, sa place, sa mise en vente. */
export interface AdminCreditPack {
  id: string;
  nameFr: string;
  nameEn: string;
  credits: number;
  priceMinor: number;
  position: number;
  isOnSale: boolean;
}

/** Les packs d'un pays ; `version` accompagne toute modification (RC5). */
export interface CountryPacks {
  currency: string;
  version: number;
  featuredPackId: string | null;
  packs: AdminCreditPack[];
}

/** Bornes de la fiche (UC-077 R2). */
export const PACK_MAX_CREDITS = 1000;
export const PACK_MIN_PRICE_PER_CREDIT_MINOR = 10;
export const PACK_MAX_PRICE_MINOR = 100_000_000;
export const PACK_NAME_MAX = 40;

export interface PackDraft {
  nameFr: string;
  nameEn: string;
  credits: string;
  price: string;
  position: string;
}

export interface PackValues {
  nameFr: string;
  nameEn: string;
  credits: number;
  priceMinor: number;
  position: number;
}

export interface PackIssues {
  nameFr?: true;
  nameEn?: true;
  credits?: true;
  price?: true;
  position?: true;
}

export const toPackDraft = (
  pack: AdminCreditPack | undefined,
  currency: string,
): PackDraft => ({
  nameFr: pack?.nameFr ?? "",
  nameEn: pack?.nameEn ?? "",
  credits: pack ? String(pack.credits) : "",
  price: pack ? String(toMajorUnits(pack.priceMinor, currency)) : "",
  position: pack ? String(pack.position) : "1",
});

/** UC-077 R2 : un prix plancher par crédit et un plafond, contre la faute de frappe. */
const isPriceAllowed = (priceMinor: number, credits: number | null): boolean =>
  priceMinor > 0 &&
  priceMinor <= PACK_MAX_PRICE_MINOR &&
  (credits === null || priceMinor >= credits * PACK_MIN_PRICE_PER_CREDIT_MINOR);

const integerIn = (text: string, max: number): number | null => {
  if (!/^\d+$/.test(text.trim())) return null;
  const value = Number(text.trim());
  return value >= 1 && value <= max ? value : null;
};

const nameOf = (text: string): string | null => {
  const name = text.trim();
  return name.length >= 1 && name.length <= PACK_NAME_MAX ? name : null;
};

/** Valide la saisie : des valeurs prêtes à envoyer, ou les champs à corriger. */
export function readPackDraft(
  draft: PackDraft,
  currency: string,
): { values: PackValues } | { issues: PackIssues } {
  const nameFr = nameOf(draft.nameFr);
  const nameEn = nameOf(draft.nameEn);
  const credits = integerIn(draft.credits, PACK_MAX_CREDITS);
  const priceMinor = parseMinorUnits(draft.price, currency);
  const position = integerIn(draft.position, Number.MAX_SAFE_INTEGER);

  if (
    nameFr !== null &&
    nameEn !== null &&
    credits !== null &&
    priceMinor !== null &&
    isPriceAllowed(priceMinor, credits) &&
    position !== null
  )
    return { values: { nameFr, nameEn, credits, priceMinor, position } };

  return {
    issues: {
      ...(nameFr === null && { nameFr: true }),
      ...(nameEn === null && { nameEn: true }),
      ...(credits === null && { credits: true }),
      ...((priceMinor === null || !isPriceAllowed(priceMinor, credits)) && {
        price: true,
      }),
      ...(position === null && { position: true }),
    },
  };
}

/**
 * UC-077 R3 : l'aperçu tel que le candidat le verra, avec le prix par crédit,
 * pour repérer une faute de frappe. `null` tant que crédits et prix sont illisibles.
 */
export function packPreview(draft: PackDraft, currency: string) {
  const credits = integerIn(draft.credits, PACK_MAX_CREDITS);
  const priceMinor = parseMinorUnits(draft.price, currency);
  if (credits === null || priceMinor === null || priceMinor <= 0) return null;
  const price = toMajorUnits(priceMinor, currency);
  return { credits, price, pricePerCredit: price / credits };
}

/** En vente (dans l'ordre des candidats), puis retirés. */
export function splitPacks(packs: readonly AdminCreditPack[]) {
  const ordered = [...packs].sort((a, b) => a.position - b.position);
  return {
    onSale: ordered.filter((pack) => pack.isOnSale),
    withdrawn: ordered.filter((pack) => !pack.isOnSale),
  };
}
