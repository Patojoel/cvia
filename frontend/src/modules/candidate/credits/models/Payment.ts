import type { ErrorState } from "@/shared/errors/getErrorState";

import type { CreditPack } from "./CreditPack";

/** Moyen de paiement Mobile Money ; `other` pour un code que ce front ne connaît pas encore. */
export type PaymentMethodCode = "mtn_momo" | "orange_money" | "other";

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
