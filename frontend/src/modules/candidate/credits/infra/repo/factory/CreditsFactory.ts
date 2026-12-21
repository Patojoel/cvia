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

type Schemas = components["schemas"];
export type MyCreditsApiDto = Schemas["MyCreditsReadModel"];
export type CreditEntryApiDto = Schemas["CreditEntryReadModel"];
export type CreditPacksApiDto = Schemas["CreditPacksReadModel"];
export type CreditPackApiDto = Schemas["CreditPackReadModel"];

const KNOWN_KINDS: readonly CreditEntryKind[] = ["welcome_bonus"];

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
}
