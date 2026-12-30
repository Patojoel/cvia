import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { CitiesReadGateway } from "../../../gateway/read/CitiesReadGateway";
import { jobSearchesApiRoutes } from "../api-routes/job-searches-api-routes";
import { JobSearchesFactory } from "../factory/JobSearchesFactory";

/** Un fichier statique du site (`public/cities`), pas l'API : adresse entière. */
export class HttpCitiesReadGateway
  extends HttpProvider
  implements CitiesReadGateway
{
  async listCities(
    countryCode: string,
    signal?: AbortSignal,
  ): Promise<string[]> {
    const body = await this.getWithResult<unknown>({
      url: new URL(
        jobSearchesApiRoutes.cities(countryCode),
        window.location.origin,
      ).href,
      signal,
    });
    return JobSearchesFactory.citiesFromApi(body);
  }
}
