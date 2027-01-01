import { ALL_COUNTRY_CODES } from "./Countries";
import type { JobSearchPrice } from "./JobSearch";

/** Ce que le candidat a choisi et retrouve en revenant (pas les dates). */
export interface SearchChoices {
  /** `null` : le pays du compte ; `""` : partout dans le monde. */
  countryCode: string | null;
  /** `""` : toutes les villes. */
  town: string;
  isRemote: boolean;
  offers: number;
}

export const DEFAULT_CHOICES: SearchChoices = {
  countryCode: null,
  town: "",
  isRemote: false,
  offers: 10,
};

/** R5 : « partout » seulement à distance ; un pays inconnu revient au compte. */
export function effectiveCountry(
  choices: SearchChoices,
  accountCountry: string,
): string {
  const picked = choices.countryCode;
  if (picked === "" && choices.isRemote) return "";
  return picked && ALL_COUNTRY_CODES.includes(picked) ? picked : accountCountry;
}

/** R4 : une ville appartient à son pays. */
export const pickCountry = (
  choices: SearchChoices,
  countryCode: string,
  accountCountry: string,
): SearchChoices => ({
  ...choices,
  countryCode,
  town:
    countryCode === effectiveCountry(choices, accountCountry)
      ? choices.town
      : "",
});

export const setRemote = (
  choices: SearchChoices,
  isRemote: boolean,
): SearchChoices =>
  !isRemote && choices.countryCode === ""
    ? { ...choices, isRemote, countryCode: null, town: "" }
    : { ...choices, isRemote };

/** Les villes proposées : celle du CV d'abord, au pays du compte seulement. */
export const townList = (
  fromCv: readonly string[],
  ofCountry: readonly string[],
  isAccountCountry: boolean,
): string[] => [
  ...new Set([...(isAccountCountry ? fromCv.slice(0, 1) : []), ...ofCountry]),
];

/** R2 : un crédit paie deux offres, arrondi au-dessus. */
export const priceOfOffers = (offers: number): number => Math.ceil(offers / 2);

/** R1, si l'API n'a pas encore répondu. */
/** La plus petite recherche : 10 offres, 5 crédits (UC-112 R1). */
export const FALLBACK_PRICE: JobSearchPrice = { offers: 10, credits: 5 };

/**
 * Le prix du nombre choisi, sinon le plus proche en dessous : qui veut 20
 * offres quand il en reste 14 les prend toutes (UC-121 R3).
 */
export const priceFor = (
  prices: readonly JobSearchPrice[],
  offers: number,
): JobSearchPrice =>
  prices.findLast((price) => price.offers <= offers) ??
  prices[0] ??
  FALLBACK_PRICE;

/** Ce qui sort de `localStorage` n'est pas sûr : tout ou rien. */
export function parseChoices(raw: string | null): SearchChoices {
  try {
    const kept: unknown = JSON.parse(raw ?? "null");
    if (typeof kept !== "object" || kept === null) return DEFAULT_CHOICES;
    const { countryCode, town, isRemote, offers } = kept as Record<
      string,
      unknown
    >;
    return (countryCode === null || typeof countryCode === "string") &&
      typeof town === "string" &&
      typeof isRemote === "boolean" &&
      typeof offers === "number"
      ? { countryCode, town, isRemote, offers }
      : DEFAULT_CHOICES;
  } catch {
    return DEFAULT_CHOICES;
  }
}
