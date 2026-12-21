import type { GetMyCreditsResponse } from "../../usecases/get-my-credits/GetMyCreditsResponse";

/** Port de lecture du module : implémenté par `HttpCreditsReadGateway`, ou par un fake en test. */
export interface CreditsReadGateway {
  getMyCredits(signal?: AbortSignal): Promise<GetMyCreditsResponse>;
}
