import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AuthReadGateway } from "../../../gateway/read/AuthReadGateway";
import type { Country } from "../../../models/Country";
import type { SessionUser } from "../../../models/SessionUser";
import { authApiRoutes } from "../api-routes/auth-api-routes";
import {
  AuthFactory,
  type CountryApiDto,
  type MeApiDto,
} from "../factory/AuthFactory";

export class HttpAuthReadGateway
  extends HttpProvider
  implements AuthReadGateway
{
  async listCountries(signal?: AbortSignal): Promise<Country[]> {
    const body = await this.getWithResult<CountryApiDto[]>({
      url: authApiRoutes.countries,
      signal,
    });
    return body.map(AuthFactory.fromCountryApi);
  }

  async getMe(signal?: AbortSignal): Promise<SessionUser> {
    const body = await this.getWithResult<MeApiDto>({
      url: authApiRoutes.me,
      signal,
    });
    return AuthFactory.fromMeApi(body);
  }
}
