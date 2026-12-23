import type { CvDocument } from "./CvDocument";

export type TailoredCvStatus = "generating" | "ready" | "failed";

/** UC-060 : un CV adapté à une offre, et son statut déduit par l'API. */
export interface TailoredCv {
  id: string;
  offerId: string;
  title: string;
  status: TailoredCvStatus;
  errorCode: string | null;
  document: CvDocument | null;
  language: "fr" | "en";
  scoreBefore: number | null;
  scoreAfter: number | null;
  /** CVA-03 : les compétences de l'offre encore absentes. */
  missing: string[];
  version: number;
  createdAt: string;
}

/** UC-061 R1 : une carte de Mes CV. */
export interface TailoredCvCard {
  id: string;
  offerId: string;
  title: string;
  status: TailoredCvStatus;
  scoreAfter: number | null;
  createdAt: string;
}

/** UC-060 R1 : le prix d'un CV adapté. */
export const TAILOR_COST = 3;
export const TAILORED_TITLE_MAX = 60;
export const TAILORED_POLL_MS = 2000;

/** La génération se relit tant qu'elle n'est pas finie (moins de 30 s, R5). */
export const tailoredPollingInterval = (cv: TailoredCv | undefined): number =>
  cv === undefined || cv.status === "generating" ? TAILORED_POLL_MS : 0;

/** UC-060 R10 : le candidat a déjà un CV pour cette offre. */
export const hasCvForOffer = (
  cards: readonly TailoredCvCard[] | undefined,
  offerId: string,
): boolean => (cards ?? []).some((card) => card.offerId === offerId);

/** CVA-03 : ce que l'adaptation a gagné, jamais négatif à l'affichage. */
export const scoreGain = (
  cv: Pick<TailoredCv, "scoreBefore" | "scoreAfter">,
): number => Math.max(0, (cv.scoreAfter ?? 0) - (cv.scoreBefore ?? 0));

/** UC-061 R2 : 1 à 60 caractères, espaces du bord ignorés. */
export const isTailoredTitleValid = (title: string): boolean => {
  const length = title.trim().length;
  return length > 0 && length <= TAILORED_TITLE_MAX;
};

export const TAILOR_LANGUAGES = ["fr", "en"] as const;
export type TailorLanguage = (typeof TAILOR_LANGUAGES)[number];

/** UC-060 R1 : le solde couvre le prix ; sinon, le bouton mène à la recharge. */
export const canAffordTailor = (balance: number | undefined): boolean =>
  (balance ?? 0) >= TAILOR_COST;
