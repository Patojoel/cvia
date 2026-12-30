import {
  addDays,
  closedRange,
  isWithin,
  type DayBounds,
} from "@/shared/utils/calendar";

import { daysAgo } from "../../job-searches/models/JobSearch";
import { matchesSearch } from "../../job-searches/models/searchText";
import { isoDay } from "../../offers/models/JobOffer";
import { calendarDaysBetween, type ApplicationStage } from "./Application";

/** UC-113 R2 : les étapes, déduites par l'API. */
export const OFFER_STEPS = ["new", "to_send", "sent", "answered"] as const;
export type OfferStep = (typeof OFFER_STEPS)[number];

/** Où en est la candidature d'une offre. */
export interface OfferApplication {
  id: string;
  stage: ApplicationStage;
  interviewAt: string | null;
  lastSentAt: string;
  isFollowUpDue: boolean;
}

/** Une ligne du tableau « Mes offres ». */
export interface MyOffer {
  /** Le même avant et après l'ouverture de l'offre. */
  id: string;
  /** Trouvée par une recherche, reçue d'une alerte ou donnée par le candidat. */
  origin: "search" | "alert" | "own";
  searchId: string | null;
  /** Faux : à ouvrir avant de pouvoir postuler. */
  isOpened: boolean;
  title: string;
  company: string;
  location: string;
  /** Vide : pays inconnu. */
  countryCode: string;
  isRemote: boolean;
  postedOn: string | null;
  deadline: string | null;
  addedAt: string;
  /** Pourquoi elle convient, en une phrase, ou vide. */
  reason: string;
  step: OfferStep;
  tailoredCvId: string | null;
  application: OfferApplication | null;
}

/** La seule action d'une ligne. */
export type OfferAction = "apply" | "send" | "followUp" | "see" | "prepare";

export function offerAction(offer: MyOffer): OfferAction {
  if (offer.step === "new") return "apply";
  if (offer.step === "to_send") return "send";
  if (offer.step === "sent")
    return offer.application?.isFollowUpDue ? "followUp" : "see";
  return offer.application?.stage === "interview" ? "prepare" : "see";
}

export type OfferState =
  | { kind: "published"; days: number; date: string }
  | { kind: "undated" }
  | { kind: "cvReady" }
  | { kind: "sent"; days: number; isFollowUpDue: boolean }
  | { kind: "interview"; at: string | null }
  | { kind: "refused" }
  | { kind: "accepted" };

/** Ce que la ligne dit de l'offre, avant d'être écrit dans la langue. */
export function offerState(offer: MyOffer, now: Date): OfferState {
  const { application } = offer;
  if (offer.step === "to_send") return { kind: "cvReady" };
  if (application && offer.step === "answered") {
    if (application.stage === "refused") return { kind: "refused" };
    if (application.stage === "accepted") return { kind: "accepted" };
    return { kind: "interview", at: application.interviewAt };
  }
  if (application && offer.step === "sent")
    return {
      kind: "sent",
      days: Math.max(
        0,
        calendarDaysBetween(new Date(application.lastSentAt), now),
      ),
      isFollowUpDue: application.isFollowUpDue,
    };
  const days = daysAgo(offer.postedOn, isoDay(now));
  return days === null || offer.postedOn === null
    ? { kind: "undated" }
    : { kind: "published", days, date: offer.postedOn };
}

/** Ce qui presse d'abord : à envoyer, nouvelles, à relancer, envoyées, réponses. */
const rank = (offer: MyOffer): number => {
  if (offer.step === "to_send") return 0;
  if (offer.step === "new") return 1;
  if (offer.step === "answered") return 4;
  return offer.application?.isFollowUpDue ? 2 : 3;
};

/** La dernière nouvelle : l'envoi, sinon la parution, sinon l'arrivée. */
const recency = (offer: MyOffer): string =>
  offer.application?.lastSentAt ??
  offer.postedOn ??
  isoDay(new Date(offer.addedAt));

export const sortOffers = (offers: readonly MyOffer[]): MyOffer[] =>
  [...offers].sort(
    (a, b) =>
      rank(a) - rank(b) ||
      recency(b).localeCompare(recency(a)) ||
      b.addedAt.localeCompare(a.addedAt),
  );

export const PERIOD_FILTERS = [
  "any",
  "today",
  "week",
  "month",
  "custom",
] as const;
export type PeriodFilter = (typeof PERIOD_FILTERS)[number];

export interface OfferFilters {
  step: OfferStep | "all";
  /** Code ISO 3166, ou vide : tous. */
  country: string;
  city: string;
  period: PeriodFilter;
  /** Les jours touchés dans le calendrier, pour `custom` ; vides sinon. */
  from: string;
  to: string;
  isRemote: boolean;
}

export const NO_FILTERS: OfferFilters = {
  step: "all",
  country: "",
  city: "",
  period: "any",
  from: "",
  to: "",
  isRemote: false,
};

const COUNTRY = /^[A-Z]{2}$/;
const DAY = /^\d{4}-\d{2}-\d{2}$/;

/** Les filtres vivent dans l'adresse ; une valeur inconnue est ignorée. */
export function readFilters(params: URLSearchParams): OfferFilters {
  const read = (name: string) => params.get(name) ?? "";
  const step = OFFER_STEPS.find((known) => known === read("step")) ?? "all";
  const period =
    PERIOD_FILTERS.find((known) => known === read("period")) ?? "any";
  const day = (name: string) =>
    period === "custom" && DAY.test(read(name)) ? read(name) : "";
  return {
    step,
    country: COUNTRY.test(read("country")) ? read("country") : "",
    city: read("city"),
    period,
    from: day("from"),
    to: day("to"),
    isRemote: read("remote") === "1",
  };
}

/** D'autres filtres, d'autres offres : on repart de la première page de `from`. */
export function writeFilters(
  filters: OfferFilters,
  from = new URLSearchParams(),
): URLSearchParams {
  const custom = filters.period === "custom";
  return new URLSearchParams(
    Object.entries({
      step: filters.step === "all" ? "" : filters.step,
      country: filters.country,
      city: filters.city,
      period: filters.period === "any" ? "" : filters.period,
      from: custom ? filters.from : "",
      to: custom ? filters.to : "",
      remote: filters.isRemote ? "1" : "",
      size: from.get("size") ?? "",
    }).filter(([, value]) => value !== ""),
  );
}

/** Le nombre de lignes par page, au choix ; le premier sans choix. */
export const OFFERS_PER_PAGE = [10, 20, 50] as const;

export interface OfferPaging {
  page: number;
  size: number;
}

/** La page vit aussi dans l'adresse : le retour depuis une offre la retrouve. */
export const readPaging = (params: URLSearchParams): OfferPaging => ({
  page: Number(params.get("page")) || 1,
  size:
    OFFERS_PER_PAGE.find((size) => String(size) === params.get("size")) ??
    OFFERS_PER_PAGE[0],
});

export function writePaging(
  params: URLSearchParams,
  { page, size }: OfferPaging,
): URLSearchParams {
  const next = new URLSearchParams(params);
  next.delete("page");
  next.delete("size");
  if (page > 1) next.set("page", String(page));
  if (size !== OFFERS_PER_PAGE[0]) next.set("size", String(size));
  return next;
}

/** Les jours de parution demandés ; `null` : toutes les annonces. */
function periodBounds(
  { period, from, to }: OfferFilters,
  today: string,
): DayBounds | null {
  if (period === "today") return { min: today, max: today };
  if (period === "week") return { min: addDays(today, -6), max: today };
  if (period === "month") return { min: addDays(today, -29), max: today };
  if (period !== "custom" || !from) return null;
  const range = closedRange({ from, to: to || null });
  return { min: range.from, max: range.to };
}

/** Tous les filtres sauf l'étape. */
const matches = (
  offer: MyOffer,
  filters: OfferFilters,
  today: string,
): boolean => {
  const bounds = periodBounds(filters, today);
  return (
    (!filters.country || offer.countryCode === filters.country) &&
    (!filters.city.trim() || matchesSearch(offer.location, filters.city)) &&
    (!filters.isRemote || offer.isRemote) &&
    (!bounds || (!!offer.postedOn && isWithin(offer.postedOn, bounds)))
  );
};

export type StepCounts = Record<OfferStep | "all", number>;

/** La liste montrée, rangée, et le nombre d'offres à chaque étape. */
export function boardView(
  offers: readonly MyOffer[],
  filters: OfferFilters,
  today: string,
): { offers: MyOffer[]; counts: StepCounts } {
  const found = offers.filter((offer) => matches(offer, filters, today));
  const counts: StepCounts = {
    all: found.length,
    new: 0,
    to_send: 0,
    sent: 0,
    answered: 0,
  };
  for (const offer of found) counts[offer.step]++;
  return {
    offers: sortOffers(
      filters.step === "all"
        ? found
        : found.filter((offer) => offer.step === filters.step),
    ),
    counts,
  };
}

/** Le nombre affiché sur « Filtrer » : l'étape a ses propres pilules. */
export const activeFilterCount = (filters: OfferFilters): number =>
  [
    filters.country !== "",
    filters.city.trim() !== "",
    filters.period !== "any" &&
      (filters.period !== "custom" || filters.from !== ""),
    filters.isRemote,
  ].filter(Boolean).length;

/** Les pays du tableau, sans doublon : les seuls proposés au filtre. */
export const countriesOf = (offers: readonly MyOffer[]): string[] => [
  ...new Set(offers.map((offer) => offer.countryCode).filter(Boolean)),
];
