import type { AccountQuery } from "../../models/accountQuery";
import type { FoundAccount, SupportAccount } from "../../models/SupportAccount";

export interface AccountsReadGateway {
  searchAccounts(
    query: AccountQuery,
    signal?: AbortSignal,
  ): Promise<FoundAccount[]>;
  /** UC-075 : ouvrir une fiche l'inscrit au journal (le serveur l'écrit). */
  openSupportAccount(
    userId: string,
    signal?: AbortSignal,
  ): Promise<SupportAccount>;
}
