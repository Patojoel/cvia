import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { CreditsReadGateway } from "../../../gateway/read/CreditsReadGateway";
import type { GetMyCreditPacksResponse } from "../../../usecases/get-my-credit-packs/GetMyCreditPacksResponse";
import type { GetMyCreditsResponse } from "../../../usecases/get-my-credits/GetMyCreditsResponse";
import { creditsApiRoutes } from "../api-routes/credits-api-routes";
import {
  CreditsFactory,
  type CreditPacksApiDto,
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

  async listMyCreditPacks(
    signal?: AbortSignal,
  ): Promise<GetMyCreditPacksResponse> {
    const body = await this.getWithResult<CreditPacksApiDto>({
      url: creditsApiRoutes.myCreditPacks,
      signal,
    });
    return CreditsFactory.packsFromApi(body);
  }
}
