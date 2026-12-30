/** UC-096 : une recherche d'offres et les règles pures de son affichage. */
export type JobSearchStatus = "searching" | "ready" | "failed";

/** La proximité avec le CV, de la plus proche à la plus éloignée. */
export const OFFER_LEVELS = ["very_close", "close", "far"] as const;
export type OfferLevel = (typeof OFFER_LEVELS)[number];

export type JobSearchLanguage = "fr" | "en";

/** UC-112 R1 : tant d'offres demandées, tant de crédits réservés. */
export interface JobSearchPrice {
  offers: number;
  credits: number;
}

/** Ce qu'on propose avant de chercher. */
export interface JobSearchOptions {
  isOpen: boolean;
  prices: JobSearchPrice[];
  hasCv: boolean;
  countryCode: string;
  jobs: string[];
  towns: string[];
}

export interface FoundOffer {
  /** L'id du résultat, et de l'offre une fois ouverte. */
  id: string;
  title: string;
  company: string;
  location: string;
  isRemote: boolean;
  excerpt: string;
  /** R9 : trop courte pour bien adapter un CV. */
  isShort: boolean;
  /** `null` si l'adresse n'est pas en https : on ne l'affiche pas. */
  url: string | null;
  postedOn: string | null;
  level: OfferLevel | null;
  reason: string;
  isOpened: boolean;
}

export interface JobSearch {
  id: string;
  job: string;
  /** Vide : tout le pays. */
  town: string;
  /** Vide : partout dans le monde. */
  countryCode: string;
  isRemote: boolean;
  /** Sans dates : les 30 derniers jours. */
  from: string | null;
  to: string | null;
  requestedOffers: number;
  /** R2 : les crédits pris (réservés tant qu'elle cherche). */
  price: number;
  refundedCredits: number;
  tailoredCvId: string | null;
  status: JobSearchStatus;
  errorCode: string | null;
  requestedAt: string;
  offers: FoundOffer[];
}

export interface JobSearchSummary {
  id: string;
  job: string;
  town: string;
  countryCode: string;
  isRemote: boolean;
  status: JobSearchStatus;
  errorCode: string | null;
  offerCount: number;
  requestedAt: string;
}

export const JOB_MAX = 80;
export const TOWN_MAX = 60;
export const JOB_SEARCH_POLL_MS = 2000;
export const NO_JOB_FOUND = "NO_JOB_FOUND";
/** Au-delà, un groupe (ou la liste des recherches) se replie. */
export const VISIBLE_COUNT = 3;

/** La recherche se relit tant qu'elle cherche. */
export const jobSearchPollingInterval = (
  status: JobSearchStatus | undefined,
): number =>
  status === undefined || status === "searching" ? JOB_SEARCH_POLL_MS : 0;

/** Les adresses viennent d'Internet : un lien seulement en https. */
export const httpsUrl = (url: string | null | undefined): string | null =>
  url && /^https:\/\//i.test(url) ? url : null;

export type SearchPhase = "searching" | "ready" | "none" | "failed";

/** Rien trouvé (écran à part) n'est pas une panne. */
export const searchPhase = (
  search: Pick<JobSearch, "status" | "errorCode" | "offers">,
): SearchPhase => {
  if (search.status === "searching") return "searching";
  if (search.status === "failed")
    return search.errorCode === NO_JOB_FOUND ? "none" : "failed";
  return search.offers.length === 0 ? "none" : "ready";
};

/**
 * UC-103 : ce qu'une alerte reprendrait de cette recherche. Une alerte cherche
 * au pays du compte et sur place : ailleurs, « ces offres » serait faux.
 */
export const alertSearchOf = (
  search: Pick<JobSearch, "job" | "town" | "countryCode" | "isRemote">,
  accountCountry: string | undefined,
): Pick<JobSearch, "job" | "town"> | null =>
  !search.isRemote && search.countryCode === accountCountry
    ? { job: search.job, town: search.town }
    : null;

export interface OfferGroup {
  level: OfferLevel | "unranked";
  offers: FoundOffer[];
}

const newestFirst = (a: FoundOffer, b: FoundOffer): number =>
  (b.postedOn ?? "").localeCompare(a.postedOn ?? "");

/**
 * R6 : Très proches, Proches, Éloignées, dans l'ordre reçu. Les offres sans
 * niveau (comparaison en panne) vont dans un seul groupe, par date.
 */
export const groupOffers = (offers: readonly FoundOffer[]): OfferGroup[] =>
  [
    ...OFFER_LEVELS.map((level) => ({
      level,
      offers: offers.filter((offer) => offer.level === level),
    })),
    {
      level: "unranked" as const,
      offers: offers.filter((offer) => offer.level === null).sort(newestFirst),
    },
  ].filter((group) => group.offers.length > 0);

/** Aucune offre n'a pu être comparée au CV : on le dit. */
export const isUncompared = (offers: readonly FoundOffer[]): boolean =>
  offers.length > 0 && offers.every((offer) => offer.level === null);

/** Le nombre de jours écoulés depuis une date ISO (AAAA-MM-JJ) ; jamais négatif. */
export const daysAgo = (date: string | null, today: string): number | null => {
  if (date === null) return null;
  const days = Math.round((Date.parse(today) - Date.parse(date)) / 86_400_000);
  return Number.isNaN(days) ? null : Math.max(0, days);
};

/** R4 : ce qui est écrit dans le champ libre l'emporte sur la puce. */
export const chosenJob = (
  written: string,
  picked: string | null,
  jobs: readonly string[],
): string => {
  if (written.trim() !== "") return written.trim();
  return picked !== null && jobs.includes(picked) ? picked : (jobs[0] ?? "");
};

/** Comme le métier ; `""` (tout le pays) est un choix, `null` est « pas encore choisi ». */
export const chosenTown = (
  written: string,
  picked: string | null,
  towns: readonly string[],
): string => {
  if (written.trim() !== "") return written.trim();
  if (picked === "" || (picked !== null && towns.includes(picked)))
    return picked;
  return towns[0] ?? "";
};

/** R1 : ce qui manque pour payer la recherche ; 0 tant que le solde est inconnu. */
export const missingCredits = (
  balance: number | undefined,
  cost: number,
): number => (balance === undefined ? 0 : Math.max(0, cost - balance));

/** Un métier au milieu d'une phrase : « Aide-comptable » devient « aide-comptable », un sigle reste. */
export const jobInSentence = (job: string): string =>
  /^\p{Lu}\p{Ll}/u.test(job)
    ? job.charAt(0).toLocaleLowerCase("fr") + job.slice(1)
    : job;

/** « d'aide-comptable », « de caissière » (élision du français). */
export const ofJobInFrench = (job: string): string => {
  const word = jobInSentence(job);
  return /^[aeiouyàâéèêëîïôûh]/i.test(word) ? `d’${word}` : `de ${word}`;
};

/** Les CV adaptés d'où une recherche peut partir : les prêts, le plus récent d'abord. */
export const readyTailoredCvs = <
  TCv extends { status: string; createdAt: string },
>(
  cards: readonly TCv[] | undefined,
): TCv[] | undefined =>
  cards
    ?.filter((card) => card.status === "ready")
    .sort((a, b) => b.createdAt.localeCompare(a.createdAt));
