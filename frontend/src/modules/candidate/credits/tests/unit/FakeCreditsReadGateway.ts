import type { CreditsReadGateway } from "../../gateway/read/CreditsReadGateway";
import { NO_PACKS, type CreditPacks } from "../../models/CreditPack";
import type { MyCredits } from "../../models/MyCredits";

/** Fake écrit à la main (pas de mock de module, CLAUDE.md). */
export class FakeCreditsReadGateway implements CreditsReadGateway {
  calls = 0;
  packsCalls = 0;
  packsAnswer: () => Promise<CreditPacks> = async () => NO_PACKS;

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

  async listMyCreditPacks(): Promise<CreditPacks> {
    this.packsCalls += 1;
    return this.packsAnswer();
  }
}
