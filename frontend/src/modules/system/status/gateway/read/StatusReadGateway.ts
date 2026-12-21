import type { GetApiStatusResponse } from "../../usecases/get/GetApiStatusResponse";

/** Port de lecture du module : implémenté par `HttpStatusReadGateway`, ou par un fake en test. */
export interface StatusReadGateway {
  getStatus(signal?: AbortSignal): Promise<GetApiStatusResponse>;
}
