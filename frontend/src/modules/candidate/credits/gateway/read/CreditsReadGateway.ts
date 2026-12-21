import type { GetMyCreditPacksResponse } from "../../usecases/get-my-credit-packs/GetMyCreditPacksResponse";
import type { GetMyCreditsResponse } from "../../usecases/get-my-credits/GetMyCreditsResponse";

/** Port de lecture du module : implémenté par `HttpCreditsReadGateway`, ou par un fake en test. */
export interface CreditsReadGateway {
  getMyCredits(signal?: AbortSignal): Promise<GetMyCreditsResponse>;
  /** UC-022 : les packs du pays du compte. */
  listMyCreditPacks(signal?: AbortSignal): Promise<GetMyCreditPacksResponse>;
}
