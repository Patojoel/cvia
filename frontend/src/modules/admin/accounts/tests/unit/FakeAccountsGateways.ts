import type { AccountsReadGateway } from "../../gateway/read/AccountsReadGateway";
import type { AccountsWriteGateway } from "../../gateway/write/AccountsWriteGateway";
import type { AccountQuery } from "../../models/accountQuery";
import type { FoundAccount, SupportAccount } from "../../models/SupportAccount";
import type { AdjustCreditsCommand } from "../../usecases/adjust-credits/AdjustCreditsCommand";
import type { AdjustCreditsResponse } from "../../usecases/adjust-credits/AdjustCreditsResponse";

export const SHEET: SupportAccount = {
  account: {
    registeredAt: "2026-12-12T09:00:00Z",
    countryCode: "CM",
    uiLanguage: "fr",
    hasVerifiedPhone: true,
    hasGoogle: false,
    hasVerifiedEmail: false,
    deletionRequestedAt: null,
    isAdmin: false,
  },
  balance: { available: 14, offered: 5, nextOfferedExpiry: null },
  movements: [],
  payments: [],
  aiJobs: [],
};

export class FakeAccountsReadGateway implements AccountsReadGateway {
  accounts: FoundAccount[] = [];
  sheet: SupportAccount = SHEET;
  searches: AccountQuery[] = [];
  views = 0;

  async searchAccounts(query: AccountQuery) {
    this.searches.push(query);
    return this.accounts;
  }

  async openSupportAccount() {
    this.views += 1;
    return this.sheet;
  }
}

export class FakeAccountsWriteGateway implements AccountsWriteGateway {
  commands: AdjustCreditsCommand[] = [];
  failure: Error | null = null;

  async adjustCredits(
    command: AdjustCreditsCommand,
  ): Promise<AdjustCreditsResponse> {
    this.commands.push(command);
    if (this.failure) throw this.failure;
    return { available: 17, offered: 5 };
  }
}
