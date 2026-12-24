export type JobOfferSource = "text" | "image" | "link" | "other";
export type JobOfferStatus = "reading" | "ready" | "failed";

export const CONTRACT_TYPES = [
  "cdi",
  "cdd",
  "internship",
  "freelance",
  "temporary",
  "other",
] as const;
export type ContractType = (typeof CONTRACT_TYPES)[number] | "";
export type OfferLanguage = "fr" | "en";

/** UC-053 : la fiche lue dans l'offre ; un champ non trouvé reste vide, jamais inventé. */
export interface JobOfferSheet {
  title: string;
  company: string;
  location: string;
  contractType: ContractType;
  missions: string[];
  skills: string[];
  education: string;
  experience: string;
  language: OfferLanguage;
  /** Date ISO (AAAA-MM-JJ) ou rien. */
  deadline: string | null;
}

/** Une offre du candidat et son statut déduit par l'API. */
export interface JobOffer {
  id: string;
  source: JobOfferSource;
  status: JobOfferStatus;
  errorCode: string | null;
  sheet: JobOfferSheet | null;
  version: number;
  createdAt: string;
}

/** UC-054 : le score sur 100 et les compétences présentes ou manquantes dans le CV global. */
export interface JobOfferMatch {
  score: number;
  present: string[];
  missing: string[];
}

export const OFFER_POLL_MS = 2000;

/** L'offre se relit tant que sa lecture n'est pas finie. */
export const offerPollingInterval = (offer: JobOffer | undefined): number =>
  offer === undefined || offer.status === "reading" ? OFFER_POLL_MS : 0;

/** UC-053 R3 : la date limite est passée (comparaison de dates ISO, sans heure). */
export const isDeadlinePassed = (
  sheet: Pick<JobOfferSheet, "deadline">,
  today: string,
): boolean => sheet.deadline !== null && sheet.deadline < today;

/** Le jour local au format ISO, pour comparer à la date limite. */
export const isoDay = (date: Date): string => {
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${date.getFullYear()}-${month}-${day}`;
};

/** Sous le titre d'une offre : « Entreprise, lieu », ce qui est connu seulement. */
export const offerEmployer = (
  sheet: Pick<JobOfferSheet, "company" | "location">,
): string =>
  [sheet.company, sheet.location]
    .map((part) => part.trim())
    .filter((part) => part !== "")
    .join(", ");

export type MatchLevel = "high" | "medium" | "low";

/** Le niveau du score, pour sa couleur et sa phrase. */
export const matchLevel = (score: number): MatchLevel =>
  score >= 70 ? "high" : score >= 40 ? "medium" : "low";

/** Les champs de la fiche à montrer : seulement ceux qui sont remplis. */
export const filledSheetRows = (
  sheet: JobOfferSheet,
): {
  field:
    | "company"
    | "location"
    | "contractType"
    | "education"
    | "experience"
    | "deadline";
  value: string;
}[] =>
  (
    [
      ["company", sheet.company],
      ["location", sheet.location],
      ["contractType", sheet.contractType],
      ["education", sheet.education],
      ["experience", sheet.experience],
      ["deadline", sheet.deadline ?? ""],
    ] as const
  )
    .filter(([, value]) => value.trim() !== "")
    .map(([field, value]) => ({ field, value }));
