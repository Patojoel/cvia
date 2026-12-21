import type { CreditsReadGateway } from "../../gateway/read/CreditsReadGateway";
import type { MyCredits } from "../../models/MyCredits";

/** Fake écrit à la main (pas de mock de module, CLAUDE.md). */
export class FakeCreditsReadGateway implements CreditsReadGateway {
  calls = 0;

  constructor(
    public answer: () => Promise<MyCredits> = async () => ({
      balance: 0,
      entries: [],
    }),
  ) {}

  async getMyCredits(): Promise<MyCredits> {
    this.calls += 1;
    return this.answer();
  }
}
