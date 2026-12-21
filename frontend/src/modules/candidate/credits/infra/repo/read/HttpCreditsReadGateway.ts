import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { CreditsReadGateway } from "../../../gateway/read/CreditsReadGateway";
import type { GetMyCreditsResponse } from "../../../usecases/get-my-credits/GetMyCreditsResponse";
import { creditsApiRoutes } from "../api-routes/credits-api-routes";
import {
  CreditsFactory,
  type MyCreditsApiDto,
} from "../factory/CreditsFactory";

export class HttpCreditsReadGateway
  extends HttpProvider
  implements CreditsReadGateway
{
  async getMyCredits(signal?: AbortSignal): Promise<GetMyCreditsResponse> {
    const body = await this.getWithResult<MyCreditsApiDto>({
      url: creditsApiRoutes.myCredits,
      signal,
    });
    return CreditsFactory.fromApi(body);
  }
}
