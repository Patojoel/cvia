import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { ReferralReadGateway } from "../../../gateway/read/ReferralReadGateway";
import type { GetMyReferralResponse } from "../../../usecases/get-my-referral/GetMyReferralResponse";
import { referralApiRoutes } from "../api-routes/referral-api-routes";
import {
  ReferralFactory,
  type MyReferralApiDto,
} from "../factory/ReferralFactory";

export class HttpReferralReadGateway
  extends HttpProvider
  implements ReferralReadGateway
{
  async getMyReferral(signal?: AbortSignal): Promise<GetMyReferralResponse> {
    const body = await this.getWithResult<MyReferralApiDto>({
      url: referralApiRoutes.myReferral,
      signal,
    });
    return ReferralFactory.fromApi(body);
  }
}
