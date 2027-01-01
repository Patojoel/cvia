/** Un compte trouvé (UC-074) : l'API ne rend ni nom, ni numéro, ni e-mail. */
export interface FoundAccount {
  userId: string;
  countryCode: string;
  uiLanguage: string;
  registeredAt: string | null;
  deletionRequestedAt: string | null;
}

export type MovementKind =
  | "welcome_bonus"
  | "referral_bonus"
  | "purchase"
  | "expiry"
  | "debit"
  | "refund"
  | "adjustment"
  | "other";

export interface SupportMovement {
  kind: MovementKind;
  amount: number;
  createdAt: string;
  expiresAt: string | null;
  adjustmentReason: CorrectionReason | null;
}

export type PaymentStatus =
  "pending" | "expired" | "confirmed" | "failed" | "other";

export interface SupportPayment {
  /** `null` : l'API ne le rend pas, ce paiement ne peut pas être choisi. */
  id: string;
  requestedAt: string;
  packName: string;
  credits: number;
  amountMinor: number;
  currency: string;
  method: string;
  providerRef: string | null;
  status: PaymentStatus;
}

export type AiJobStatus = "pending" | "succeeded" | "failed" | "other";

export interface SupportAiJob {
  id: string;
  requestedAt: string;
  kind: string;
  status: AiJobStatus;
  errorCode: string | null;
  reservedCredits: number | null;
  reservationOutcome: "debited" | "refunded" | null;
}

/** Fiche de support (UC-075), sans aucun contenu de CV ni de lettre. */
export interface SupportAccount {
  account: {
    registeredAt: string | null;
    countryCode: string;
    uiLanguage: string;
    hasVerifiedPhone: boolean;
    hasGoogle: boolean;
    hasVerifiedEmail: boolean;
    deletionRequestedAt: string | null;
    isAdmin: boolean;
  };
  balance: {
    available: number;
    offered: number;
    nextOfferedExpiry: string | null;
  };
  movements: SupportMovement[];
  payments: SupportPayment[];
  aiJobs: SupportAiJob[];
}

export const CORRECTION_REASONS = [
  "task_refund",
  "uncredited_payment",
  "commercial_gesture",
  "error_reversal",
] as const;

export type CorrectionReason = (typeof CORRECTION_REASONS)[number];

/** Les huit premiers caractères : assez pour distinguer deux comptes à l'écran. */
export const shortId = (id: string): string => id.slice(0, 8);

/** Genres de tâche connus ; un genre nouveau s'affiche tel quel. */
export const AI_JOB_KINDS = [
  "application.message",
  "cv.compose",
  "cv.compose_tailor",
  "cv.import",
  "cv.improve",
  "cv.job_choices",
  "cv.letter",
  "cv.message",
  "cv.offer_grid",
  "cv.offer_judge",
  "cv.rank_offers",
  "cv.read",
  "cv.review",
  "cv.rewrite",
  "cv.score_global",
  "cv.score_tailored",
  "cv.tailor",
  "cv.tailor_check",
  "cv.tailor_experiences",
  "cv.tailor_profile",
  "cv.tailor_skills",
  "cv.transcribe",
  "cv.translate",
  "offer.compare",
  "offer.read",
  "offers.rank",
  "offers.search",
  "photo.retouch",
  "portfolio.describe",
  "posting.read",
  "source.trial",
  "trade.classify",
] as const;

export const isAiJobKind = (
  value: string,
): value is (typeof AI_JOB_KINDS)[number] =>
  (AI_JOB_KINDS as readonly string[]).includes(value);

/** Noms de marque des opérateurs : les mêmes dans les deux langues. */
export const paymentMethodName = (method: string): string =>
  ({
    mtn_momo: "MTN Mobile Money",
    orange_money: "Orange Money",
    moov_money: "Moov Money",
    wave: "Wave",
    free_money: "Free Money",
  })[method] ?? method;
