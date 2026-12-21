import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { CreditsWriteGateway } from "../../../gateway/write/CreditsWriteGateway";
import type { StartPaymentCommand } from "../../../usecases/start-payment/StartPaymentCommand";
import type { StartPaymentResponse } from "../../../usecases/start-payment/StartPaymentResponse";
import { creditsApiRoutes } from "../api-routes/credits-api-routes";
import {
  CreditsFactory,
  type StartPaymentApiDto,
  type StartPaymentApiRequest,
} from "../factory/CreditsFactory";

export class HttpCreditsWriteGateway
  extends HttpProvider
  implements CreditsWriteGateway
{
  async startPayment(
    command: StartPaymentCommand,
  ): Promise<StartPaymentResponse> {
    const body = await this.postWithResult<
      StartPaymentApiDto,
      StartPaymentApiRequest
    >({
      url: creditsApiRoutes.myPayments,
      command: CreditsFactory.toStartPaymentApi(command),
      idempotencyKey: command.idempotencyKey,
    });
    return CreditsFactory.startPaymentFromApi(body);
  }
}
