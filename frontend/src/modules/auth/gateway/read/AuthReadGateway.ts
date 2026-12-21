import type { Country } from "../../models/Country";
import type { SessionUser } from "../../models/SessionUser";

/** Port de lecture : `HttpAuthReadGateway`, ou un fake en test. */
export interface AuthReadGateway {
  listCountries(signal?: AbortSignal): Promise<Country[]>;
  getMe(signal?: AbortSignal): Promise<SessionUser>;
}
