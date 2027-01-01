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
  prices: JobSearchPrice[];
  hasCv: boolean;
  countryCode: string;
  jobs: string[];
  towns: string[];
  /** UC-121 : les pays où notre base a de quoi répondre. */
  readyCountries: string[];
  /** R14 : ce qui reste aujourd'hui, et sur 30 jours. */
  remainingSearches: number;
  remainingOffers: number;
  /** R10 : la recherche hors de notre base ; `reopensOn` est `null` si elle est ouverte ou si on ne le sait pas. */
  elsewhere: { isOpen: boolean; reopensOn: string | null };
}

/** Ni notre base, ni ailleurs : il n'y a rien à chercher pour le moment. */
export const isSearchClosed = (
  options: Pick<JobSearchOptions, "readyCountries" | "elsewhere">,
): boolean => !options.elsewhere.isOpen && options.readyCountries.length === 0;

export type SearchLimit = "JOB_SEARCH_DAILY_LIMIT" | "JOB_SEARCH_MONTHLY_LIMIT";

/**
 * R14 : dit avant de payer, pas après. Dans notre base, on donne ce qui reste ;
 * hors d'elle, une recherche qui dépasse les 300 offres est refusée.
 */
export const reachedLimit = (
  options:
    Pick<JobSearchOptions, "remainingSearches" | "remainingOffers"> | undefined,
  purchase: { offers: number; kind: "exact" | "most" } | null = null,
): SearchLimit | null => {
  if (!options) return null;
  if (options.remainingSearches <= 0) return "JOB_SEARCH_DAILY_LIMIT";
  const needed = purchase?.kind === "most" ? purchase.offers : 1;
  return options.remainingOffers < needed ? "JOB_SEARCH_MONTHLY_LIMIT" : null;
};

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
  /** Seulement pour une annonce trop courte, en https ; sinon `null`. */
  url: string | null;
  /** UC-121 R15 : l'annonce est réservée aux citoyens ou résidents du pays. */
  isResidentsOnly: boolean;
  postedOn: string | null;
  level: OfferLevel | null;
  reason: string;
  isOpened: boolean;
}

/** Une suite de la recherche : le tri selon le CV, ou chercher ailleurs. */
export const TASK_STATES = ["none", "running", "done", "failed"] as const;
export type SearchTaskState = (typeof TASK_STATES)[number];

/** UC-121 R8 : ce qu'on peut encore chercher ailleurs, ou ce que cela a donné. */
export interface SearchedElsewhere {
  state: SearchTaskState;
  isOpen: boolean;
  /** 0 : rien à proposer. */
  offers: number;
  maxCredits: number;
  foundOffers: number;
  credits: number;
  refundedCredits: number;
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
  /** UC-121 R6 : le tri arrive après les offres, et peut échouer sans les reprendre. */
  ranking: SearchTaskState;
  elsewhere: SearchedElsewhere;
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

type Progress = Pick<JobSearch, "status" | "ranking"> & {
  elsewhere: Pick<SearchedElsewhere, "state">;
};

/** Quelque chose arrive encore : les offres, leur tri, ou celles d'ailleurs. */
export const isInProgress = (search: Progress): boolean =>
  search.status === "searching" ||
  search.ranking === "running" ||
  search.elsewhere.state === "running";

/** La recherche se relit tant qu'il se passe quelque chose. */
export const jobSearchPollingInterval = (
  search: Progress | undefined,
): number =>
  search === undefined || isInProgress(search) ? JOB_SEARCH_POLL_MS : 0;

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

/** Aucune offre n'a pu être comparée au CV : on le dit, sauf si le tri est en route ou à relancer. */
export const isUncompared = (
  search: Pick<JobSearch, "offers" | "ranking">,
): boolean =>
  (search.ranking === "done" || search.ranking === "none") &&
  search.offers.length > 0 &&
  search.offers.every((offer) => offer.level === null);

/** UC-112 R2 : moins d'offres que demandé. « Ailleurs » a son propre message. */
export const partialRefund = (
  search: Pick<
    JobSearch,
    "offers" | "requestedOffers" | "price" | "refundedCredits" | "status"
  > & { elsewhere: Pick<SearchedElsewhere, "state"> },
) =>
  search.status === "ready" &&
  search.refundedCredits > 0 &&
  search.elsewhere.state === "none"
    ? {
        found: search.offers.length,
        requested: search.requestedOffers,
        taken: search.price,
        refunded: search.refundedCredits,
      }
    : null;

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
