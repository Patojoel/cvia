import type { components } from "@/shared/api/openapi";

import type {
  CreditPack,
  CreditPackCode,
  CreditPacks,
} from "../../../models/CreditPack";
import type {
  CreditEntry,
  CreditEntryKind,
  MyCredits,
} from "../../../models/MyCredits";
import type {
  Payment,
  PaymentMethodCode,
  PaymentStatus,
} from "../../../models/Payment";
import type { StartPaymentCommand } from "../../../usecases/start-payment/StartPaymentCommand";
import type { StartPaymentResponse } from "../../../usecases/start-payment/StartPaymentResponse";

type Schemas = components["schemas"];
export type MyCreditsApiDto = Schemas["MyCreditsReadModel"];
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
];

const KNOWN_METHODS: readonly PaymentMethodCode[] = [
  "mtn_momo",
  "orange_money",
];

const KNOWN_STATUSES: readonly PaymentStatus[] = [
  "pending",
  "expired",
  "confirmed",
  "failed",
];

const toMethod = (method: string): PaymentMethodCode =>
  KNOWN_METHODS.find((known) => known === method) ?? "other";

// Un statut nouveau ne doit pas laisser l'écran attendre pour toujours : il vaut « échoué ».
const toStatus = (status: string): PaymentStatus =>
  KNOWN_STATUSES.find((known) => known === status) ?? "failed";

const KNOWN_PACK_CODES: readonly CreditPackCode[] = [
  "discovery",
  "standard",
  "pro",
];

const toPackCode = (code: string): CreditPackCode =>
  KNOWN_PACK_CODES.find((known) => known === code) ?? "other";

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

  static fromApi(dto: MyCreditsApiDto): MyCredits {
    return {
      balance: dto.balance,
      offered: dto.offered,
      entries: dto.entries.map(CreditsFactory.fromEntryApi),
    };
  }

  static fromPackApi(dto: CreditPackApiDto): CreditPack {
    return {
      id: dto.id,
      code: toPackCode(dto.code),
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
    return dto.methods.map(toMethod);
  }

  static paymentFromApi(dto: PaymentApiDto): Payment {
    return {
      id: dto.id,
      status: toStatus(dto.status),
      method: toMethod(dto.method),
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
