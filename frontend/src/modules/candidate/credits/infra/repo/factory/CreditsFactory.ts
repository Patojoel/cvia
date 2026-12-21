import type { components } from "@/shared/api/openapi";

import type {
  CreditEntry,
  CreditEntryKind,
  MyCredits,
} from "../../../models/MyCredits";

type Schemas = components["schemas"];
export type MyCreditsApiDto = Schemas["MyCreditsReadModel"];
export type CreditEntryApiDto = Schemas["CreditEntryReadModel"];

const KNOWN_KINDS: readonly CreditEntryKind[] = ["welcome_bonus"];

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
}
