import type { components } from "@/shared/api/openapi";

import type { AccountQuery } from "../../../models/accountQuery";
import {
  CORRECTION_REASONS,
  type AiJobStatus,
  type FoundAccount,
  type MovementKind,
  type PaymentStatus,
  type SupportAccount,
} from "../../../models/SupportAccount";
import type { AdjustCreditsCommand } from "../../../usecases/adjust-credits/AdjustCreditsCommand";
import type { AdjustCreditsResponse } from "../../../usecases/adjust-credits/AdjustCreditsResponse";

type Schemas = components["schemas"];

export type SearchAccountsApiRequest = Schemas["SearchAccountsRequest"];
export type AccountSearchApiDto = Schemas["AccountSearchReadModel"];
export type SupportAccountApiDto = Schemas["OpenSupportAccountViewResponse"];
export type AdjustCreditsApiRequest = Schemas["AdjustCreditsRequest"];
export type AdjustCreditsApiDto = Schemas["AdjustCreditsResponse"];

const MOVEMENT_KINDS: readonly MovementKind[] = [
  "welcome_bonus",
  "referral_bonus",
  "purchase",
  "expiry",
  "debit",
  "refund",
  "adjustment",
];
const PAYMENT_STATUSES: readonly PaymentStatus[] = [
  "pending",
  "expired",
  "confirmed",
  "failed",
];
const JOB_STATUSES: readonly AiJobStatus[] = ["pending", "succeeded", "failed"];

const known = <T extends string>(list: readonly T[], value: unknown) =>
  list.find((item) => item === value);

/** Seul endroit des conversions du module. */
export const AccountsFactory = {
  toSearchApi(query: AccountQuery): SearchAccountsApiRequest {
    switch (query.kind) {
      case "email":
        return { email: query.email };
      case "id":
        return { userId: query.userId };
      default:
        return {
          phoneNumber: query.phoneNumber,
          countryCode: query.countryCode,
        };
    }
  },

  fromSearchApi(dto: AccountSearchApiDto): FoundAccount[] {
    return dto.accounts.map((account) => ({
      userId: account.userId,
      countryCode: account.countryCode,
      uiLanguage: account.uiLanguage,
      registeredAt: account.registeredAt,
      deletionRequestedAt: account.deletionRequestedAt,
    }));
  },

  fromSupportApi(dto: SupportAccountApiDto): SupportAccount {
    return {
      account: { ...dto.account },
      balance: { ...dto.balance },
      movements: dto.movements.map((movement) => ({
        kind: known(MOVEMENT_KINDS, movement.kind) ?? "other",
        amount: movement.amount,
        createdAt: movement.createdAt,
        expiresAt: movement.expiresAt,
        adjustmentReason:
          known(CORRECTION_REASONS, movement.adjustmentReason) ?? null,
      })),
      payments: dto.payments.map((payment) => ({
        ...payment,
        status: known(PAYMENT_STATUSES, payment.status) ?? "other",
      })),
      aiJobs: dto.aiJobs.map((job) => ({
        id: job.id,
        requestedAt: job.requestedAt,
        kind: job.kind,
        status: known(JOB_STATUSES, job.status) ?? "other",
        errorCode: job.errorCode,
        reservedCredits: job.reservedCredits,
        reservationOutcome:
          known(["debited", "refunded"] as const, job.reservationOutcome) ??
          null,
      })),
    };
  },

  toAdjustApi(command: AdjustCreditsCommand): AdjustCreditsApiRequest {
    return {
      amount: command.amount,
      reason: command.reason,
      comment: command.comment,
      sourceId: command.sourceId,
    };
  },

  fromAdjustApi(dto: AdjustCreditsApiDto): AdjustCreditsResponse {
    return { available: dto.available, offered: dto.offered };
  },
};
