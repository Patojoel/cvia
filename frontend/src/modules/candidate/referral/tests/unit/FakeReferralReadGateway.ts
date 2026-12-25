import type { ReferralReadGateway } from "../../gateway/read/ReferralReadGateway";
import type { Referral } from "../../models/Referral";

export const NO_REFERRAL: Referral = {
  code: "K7PQ2MXA",
  creditsEach: 5,
  earnedCredits: 0,
  referredCount: 0,
  referred: [],
};

/** Fake écrit à la main (pas de mock de module, CLAUDE.md). */
export class FakeReferralReadGateway implements ReferralReadGateway {
  calls = 0;

  constructor(
    public answer: () => Promise<Referral> = async () => NO_REFERRAL,
  ) {}

  async getMyReferral(): Promise<Referral> {
    this.calls += 1;
    return this.answer();
  }
}
