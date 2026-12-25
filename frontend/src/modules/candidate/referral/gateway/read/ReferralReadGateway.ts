import type { GetMyReferralResponse } from "../../usecases/get-my-referral/GetMyReferralResponse";

export interface ReferralReadGateway {
  getMyReferral(signal?: AbortSignal): Promise<GetMyReferralResponse>;
}
