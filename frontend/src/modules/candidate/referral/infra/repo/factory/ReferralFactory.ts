import type { components } from "@/shared/api/openapi";

import type { Referral, ReferredFriend } from "../../../models/Referral";

type Schemas = components["schemas"];
export type MyReferralApiDto = Schemas["MyReferralReadModel"];
export type ReferredApiDto = Schemas["ReferredReadModel"];

/** Toutes les conversions du module. */
export class ReferralFactory {
  static fromFriendApi(dto: ReferredApiDto): ReferredFriend {
    return {
      joinedAt: dto.joinedAt,
      rewardedAt: dto.rewardedAt ?? null,
      earnedCredits: dto.earnedCredits ?? null,
    };
  }

  static fromApi(dto: MyReferralApiDto): Referral {
    return {
      code: dto.code ?? null,
      creditsEach: dto.creditsEach,
      earnedCredits: dto.earnedCredits,
      referredCount: dto.referredCount,
      referred: dto.referred.map(ReferralFactory.fromFriendApi),
    };
  }
}
