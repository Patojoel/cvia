import type { components } from "@/shared/api/openapi";

import type { CreditPack, CreditPacks } from "../../../models/CreditPack";
import type {
  CreditEntriesPage,
  CreditEntry,
  CreditEntryKind,
  MyCredits,
} from "../../../models/MyCredits";
import {
  toPaymentMethodCode,
  type Payment,
  type PaymentMethodCode,
  type PaymentStatus,
} from "../../../models/Payment";
import type { StartPaymentCommand } from "../../../usecases/start-payment/StartPaymentCommand";
import type { StartPaymentResponse } from "../../../usecases/start-payment/StartPaymentResponse";

type Schemas = components["schemas"];
export type MyCreditsApiDto = Schemas["MyCreditsReadModel"];
export type CreditEntriesApiDto = Schemas["MyCreditEntriesReadModel"];
export type CreditEntryApiDto = Schemas["CreditEntryReadModel"];
export type CreditPacksApiDto = Schemas["CreditPacksReadModel"];
export type CreditPackApiDto = Schemas["CreditPackReadModel"];
export type PaymentMethodsApiDto = Schemas["PaymentMethodsReadModel"];
export type PaymentApiDto = Schemas["PaymentReadModel"];
export type StartPaymentApiRequest = Schemas["StartPaymentRequest"];
export type StartPaymentApiDto = Schemas["StartPaymentResponse"];

const KNOWN_KINDS: readonly CreditEntryKind[] = [
  "welcome_bonus",
  "purchase",
  "expiry",
  "debit",
  "refund",
  "referral_bonus",
  "adjustment",
];

const KNOWN_STATUSES: readonly PaymentStatus[] = [
  "pending",
  "expired",
  "confirmed",
  "failed",
];

// Un statut nouveau ne doit pas laisser l'écran attendre pour toujours : il vaut « échoué ».
const toStatus = (status: string): PaymentStatus =>
  KNOWN_STATUSES.find((known) => known === status) ?? "failed";

const toKind = (kind: string): CreditEntryKind =>
  KNOWN_KINDS.find((known) => known === kind) ?? "other";

/** Toutes les conversions du module. */
export class CreditsFactory {
  static fromEntryApi(dto: CreditEntryApiDto): CreditEntry {
    return {
      id: dto.id,
      kind: toKind(dto.kind),
      amount: dto.amount,
      createdAt: dto.createdAt,
      expiresAt: dto.expiresAt ?? null,
    };
  }

  static entriesFromApi(dto: CreditEntriesApiDto): CreditEntriesPage {
    return {
      entries: dto.entries.map(CreditsFactory.fromEntryApi),
      page: dto.page,
      total: dto.total,
    };
  }

  static fromApi(dto: MyCreditsApiDto): MyCredits {
    return {
      balance: dto.balance,
      offered: dto.offered,
      entries: dto.entries.map(CreditsFactory.fromEntryApi),
      pendingWelcomeBonus: dto.pendingWelcomeBonus,
    };
  }

  static fromPackApi(dto: CreditPackApiDto): CreditPack {
    return {
      id: dto.id,
      name: dto.name,
      credits: dto.credits,
      priceMinor: dto.priceMinor,
      isFeatured: dto.isFeatured,
    };
  }

  static packsFromApi(dto: CreditPacksApiDto): CreditPacks {
    return {
      currency: dto.currency ?? null,
      packs: dto.packs.map(CreditsFactory.fromPackApi),
    };
  }

  static paymentMethodsFromApi(dto: PaymentMethodsApiDto): PaymentMethodCode[] {
    return dto.methods.map(toPaymentMethodCode);
  }

  static paymentFromApi(dto: PaymentApiDto): Payment {
    return {
      id: dto.id,
      status: toStatus(dto.status),
      method: toPaymentMethodCode(dto.method),
      credits: dto.credits,
      amountMinor: dto.amountMinor,
      currency: dto.currency,
      requestedAt: dto.requestedAt,
      expiresAt: dto.expiresAt,
    };
  }

  /** Le corps de `POST /me/payments` : la clé part dans l'en-tête, pas dans le corps. */
  static toStartPaymentApi(
    command: StartPaymentCommand,
  ): StartPaymentApiRequest {
    return {
      packId: command.packId,
      credits: command.credits,
      priceMinor: command.priceMinor,
      method: command.method,
      payerNationalNumber: command.payerNationalNumber,
    };
  }

  static startPaymentFromApi(dto: StartPaymentApiDto): StartPaymentResponse {
    return {
      paymentId: dto.paymentId,
      credits: dto.credits,
      amountMinor: dto.amountMinor,
      currency: dto.currency,
    };
  }
}
