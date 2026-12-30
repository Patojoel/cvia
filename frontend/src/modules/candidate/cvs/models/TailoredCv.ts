import type { CvDocument } from "./CvDocument";
import type { AskedLink } from "./cvLinks";
import type { TailoringChange, TailoringStep } from "./Tailoring";

export type TailoredCvStatus = "generating" | "ready" | "failed";

/** UC-060 : un CV adapté à une offre, et son statut déduit par l'API. */
export interface TailoredCv {
  id: string;
  /** `null` : la traduction du CV global, sans offre (UC-097 R5). */
  offerId: string | null;
  isTranslation: boolean;
  title: string;
  status: TailoredCvStatus;
  errorCode: string | null;
  document: CvDocument | null;
  language: "fr" | "en";
  /** UC-069 R9 : les étapes terminées pendant la génération. */
  steps: TailoringStep[];
  /** UC-069 R10 : le CV global d'origine et les changements ; vides pour un ancien CV adapté. */
  original: CvDocument | null;
  changes: TailoringChange[];
  /** UC-108 R6 : les liens que l'offre demande et que ce CV n'a pas. */
  askedLinks: AskedLink[];
  version: number;
  createdAt: string;
}

/** UC-061 R1 : une carte de Mes CV. */
export interface TailoredCvCard {
  id: string;
  offerId: string | null;
  language: "fr" | "en" | null;
  isTranslation: boolean;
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

/** UC-060 R10 : le candidat a déjà un CV pour cette offre ; un échec n'en est pas un. */
export const hasCvForOffer = (
  cards: readonly TailoredCvCard[] | undefined,
  offerId: string,
): boolean =>
  (cards ?? []).some(
    (card) => card.offerId === offerId && card.status !== "failed",
  );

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

/** Vert à partir de 70, orange en dessous. */
export const scoreTone = (score: number): "success" | "warning" =>
  score >= 70 ? "success" : "warning";

export type TailoredCvBadge =
  | { kind: "generating"; tone: "info" }
  | { kind: "failed"; tone: "danger" }
  /** R9 : prêt, mais pas encore noté. Jamais 0. */
  | { kind: "pending"; tone: "neutral" }
  /** UC-097 : sans offre, pas de score ; la langue à la place. */
  | { kind: "language"; tone: "neutral"; language: "fr" | "en" }
  | { kind: "score"; tone: "success" | "warning"; score: number };

/** UC-061 R1 : l'étiquette d'une carte : en préparation, échec, le score ou son attente. */
export const tailoredCvBadge = (
  card: Pick<TailoredCvCard, "status" | "scoreAfter" | "offerId" | "language">,
): TailoredCvBadge => {
  if (card.status === "generating") return { kind: "generating", tone: "info" };
  if (card.status === "failed") return { kind: "failed", tone: "danger" };
  if (card.offerId === null && card.language !== null)
    return { kind: "language", tone: "neutral", language: card.language };
  const score = card.scoreAfter;
  if (score === null) return { kind: "pending", tone: "neutral" };
  return { kind: "score", tone: scoreTone(score), score };
};

const LATEST_COUNT = 3;

/** Accueil : les derniers CV adaptés, du plus récent au plus ancien. */
export const latestTailoredCvs = (
  cards: readonly TailoredCvCard[] | undefined,
): TailoredCvCard[] =>
  [...(cards ?? [])]
    .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
    .slice(0, LATEST_COUNT);
