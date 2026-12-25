import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AccountsWriteGateway } from "../../../gateway/write/AccountsWriteGateway";
import type { AdjustCreditsCommand } from "../../../usecases/adjust-credits/AdjustCreditsCommand";
import { ACCOUNTS_API_ROUTES } from "../api-routes/accounts-api-routes";
import {
  AccountsFactory,
  type AdjustCreditsApiDto,
} from "../factory/AccountsFactory";

export class HttpAccountsWriteGateway
  extends HttpProvider
  implements AccountsWriteGateway
{
  async adjustCredits(command: AdjustCreditsCommand) {
    const dto = await this.postWithResult<AdjustCreditsApiDto>({
      url: ACCOUNTS_API_ROUTES.creditAdjustments(command.userId),
      command: AccountsFactory.toAdjustApi(command),
      idempotencyKey: command.idempotencyKey,
    });
    return AccountsFactory.fromAdjustApi(dto);
  }
}
