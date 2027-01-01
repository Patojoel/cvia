import { nationalDigits } from "@/modules/auth/models/phoneNumber";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { isTopUpOpen, type CreditPack, type CreditPacks } from "./CreditPack";

/** Moyen de paiement Mobile Money ; `other` pour un code que ce front ne connaît pas encore. */
export type PaymentMethodCode =
  "mtn_momo" | "orange_money" | "moov_money" | "wave" | "free_money" | "other";

const KNOWN_METHODS: readonly PaymentMethodCode[] = [
  "mtn_momo",
  "orange_money",
  "moov_money",
  "wave",
  "free_money",
];

export const toPaymentMethodCode = (method: string): PaymentMethodCode =>
  KNOWN_METHODS.find((known) => known === method) ?? "other";

/**
 * Statut déduit par l'API (UC-023 R11) : `pending` pendant 10 minutes, puis
 * `expired` sans réponse ; `confirmed` ou `failed` à la réponse du fournisseur.
 */
export type PaymentStatus = "pending" | "expired" | "confirmed" | "failed";

/** Un paiement du compte (`GET /me/payments/{id}`). */
export interface Payment {
  id: string;
  status: PaymentStatus;
  method: PaymentMethodCode;
  credits: number;
  /** Prix figé à la création, dans la plus petite unité de la devise (R3). */
  amountMinor: number;
  currency: string;
  requestedAt: string;
  expiresAt: string;
}

/** Délai entre deux relectures d'un paiement en attente. */
export const PAYMENT_POLL_MS = 3000;

/** Le paiement se relit tant que le fournisseur n'a pas répondu. */
export const paymentPollingInterval = (payment: Payment | undefined): number =>
  payment?.status === "pending" ? PAYMENT_POLL_MS : 0;

/** Le pack choisi dans la liste du pays, ou `undefined` s'il n'y est pas (R2). */
export const findPack = (
  packs: readonly CreditPack[],
  packId: string,
): CreditPack | undefined => packs.find((pack) => pack.id === packId);

/** Les moyens connus de ce front, dans l'ordre du pays (R4). */
export const usableMethods = (
  methods: readonly PaymentMethodCode[],
): PaymentMethodCode[] => methods.filter((method) => method !== "other");

/** Les opérateurs avec lesquels recharger : aucun tant que la recharge est fermée dans le pays (UC-022 R6). */
export const topUpMethods = (
  packs: CreditPacks | undefined,
  methods: readonly PaymentMethodCode[] | undefined,
): PaymentMethodCode[] =>
  packs && methods && isTopUpOpen(packs) ? usableMethods(methods) : [];

/**
 * R5 : le numéro payeur prérempli avec celui du compte, sans l'indicatif.
 * Un compte sans numéro, ou d'un autre indicatif, commence vide.
 */
export const payerNumberFrom = (
  phoneNumber: string | null,
  dialCode: string,
): string =>
  phoneNumber?.startsWith(dialCode) ? phoneNumber.slice(dialCode.length) : "";

/**
 * UC-023 I1 : un fournisseur en panne termine le paiement en échec côté
 * serveur. Rejouer la même clé rendrait ce paiement terminé : la tentative
 * suivante prend une nouvelle clé. Une coupure réseau garde la sienne (R7).
 */
export const isPaymentAttemptSpent = (error: ErrorState): boolean =>
  error.code === "PAYMENT_UNAVAILABLE";

/**
 * UC-023 R7 : une même clé rend le premier paiement, parti vers le premier
 * numéro. Corriger le numéro après une coupure est donc une autre demande.
 */
export const isAnotherPayer = (before: string, after: string): boolean =>
  nationalDigits(before) !== nationalDigits(after);

/**
 * UC-023 R11 : les secondes qui restent pour valider. L'horloge du téléphone
 * peut être en retard : jamais plus que le délai donné par l'API.
 */
export const secondsLeftToApprove = (
  payment: Pick<Payment, "requestedAt" | "expiresAt">,
  now: number,
): number => {
  const end = Date.parse(payment.expiresAt);
  const allowed = end - Date.parse(payment.requestedAt);
  return Math.ceil(Math.min(Math.max(end - now, 0), allowed) / 1000);
};
