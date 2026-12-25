import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AccountsReadGateway } from "../../../gateway/read/AccountsReadGateway";
import type { AccountQuery } from "../../../models/accountQuery";
import { ACCOUNTS_API_ROUTES } from "../api-routes/accounts-api-routes";
import {
  AccountsFactory,
  type AccountSearchApiDto,
  type SupportAccountApiDto,
} from "../factory/AccountsFactory";

export class HttpAccountsReadGateway
  extends HttpProvider
  implements AccountsReadGateway
{
  async searchAccounts(query: AccountQuery, signal?: AbortSignal) {
    // POST : un numéro ou un e-mail ne passe jamais dans une adresse.
    const dto = await this.postWithResult<AccountSearchApiDto>({
      url: ACCOUNTS_API_ROUTES.search,
      command: AccountsFactory.toSearchApi(query),
      signal,
    });
    return AccountsFactory.fromSearchApi(dto);
  }

  async openSupportAccount(userId: string, signal?: AbortSignal) {
    const dto = await this.postWithResult<SupportAccountApiDto>({
      url: ACCOUNTS_API_ROUTES.views(userId),
      command: {},
      signal,
    });
    return AccountsFactory.fromSupportApi(dto);
  }
}
