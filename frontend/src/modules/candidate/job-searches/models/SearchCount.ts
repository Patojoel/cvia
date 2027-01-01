import type { JobSearchPrice } from "./JobSearch";
import { priceFor } from "./SearchChoices";

/** UC-121 R8, R10 : ce qu'on peut chercher hors de notre base. */
export interface ElsewhereOffer {
  isOpen: boolean;
  /** Le jour où la recherche ailleurs rouvre ; `null` si elle est ouverte ou si on ne le sait pas. */
  reopensOn: string | null;
  /** 0 : rien à proposer. */
  offers: number;
  maxCredits: number;
}

/** UC-121 R1 : ce que notre base a pour cette recherche, dit gratuitement avant de payer. */
export interface SearchCount {
  /** Faux : pays pas encore préparé, on ne connaît pas le nombre d'avance. */
  isReady: boolean;
  offers: number;
  residentsOnly: number;
  prices: JobSearchPrice[];
  elsewhere: ElsewhereOffer;
  wholeCountry: number;
  longerPeriod: number;
  /** R13 : la même recherche déjà faite, quand il ne reste rien de nouveau. */
  previousSearchId: string | null;
}

export type CountPhase =
  /** Au moins de quoi remplir une recherche. */
  | "enough"
  /** Des offres, mais moins que la plus petite recherche. */
  | "few"
  | "none"
  /** Tout ce qui existe est déjà chez le candidat. */
  | "known"
  | "unprepared"
  | "closed";

/** La plus petite recherche entière (UC-112 R1). */
const FULL_SEARCH = 10;

export function countPhase(count: SearchCount): CountPhase {
  if (!count.isReady) return count.elsewhere.isOpen ? "unprepared" : "closed";
  if (count.offers > 0) return count.offers >= FULL_SEARCH ? "enough" : "few";
  return count.previousSearchId ? "known" : "none";
}

/** Le moins de lettres pour compter : « RH » suffit. */
const JOB_MIN = 2;
export const canCount = (job: string): boolean => job.trim().length >= JOB_MIN;

/** R8 : ailleurs se propose s'il manque des offres et s'il reste du budget. */
export const canSearchElsewhere = (
  elsewhere: Pick<ElsewhereOffer, "isOpen" | "offers">,
): boolean => elsewhere.isOpen && elsewhere.offers > 0;

export interface Purchase extends JobSearchPrice {
  /** `exact` : les offres sont là. `most` : le prix maximum, on ne paie que ce qui est trouvé. */
  kind: "exact" | "most";
  isElsewhere: boolean;
}

/** R3, R8, R9 : ce que le candidat peut acheter maintenant ; `null` : rien. */
export function purchaseOf(
  count: SearchCount,
  wantedOffers: number,
): Purchase | null {
  switch (countPhase(count)) {
    case "enough":
    case "few":
      return {
        ...priceFor(count.prices, wantedOffers),
        kind: "exact",
        isElsewhere: false,
      };
    case "unprepared":
      return {
        ...priceFor(count.prices, wantedOffers),
        kind: "most",
        isElsewhere: false,
      };
    case "none":
    case "known":
      return canSearchElsewhere(count.elsewhere)
        ? {
            offers: count.elsewhere.offers,
            credits: count.elsewhere.maxCredits,
            kind: "most",
            isElsewhere: true,
          }
        : null;
    case "closed":
      return null;
  }
}
