import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type {
  CatalogReadGateway,
  PostingsFilter,
  SourcesFilter,
} from "../../../gateway/read/CatalogReadGateway";
import { CATALOG_API_ROUTES } from "../api-routes/catalog-api-routes";
import {
  CatalogFactory,
  type CatalogOverviewApiDto,
  type CatalogPostingsApiDto,
  type JobSourcesApiDto,
  type SearchMonthApiDto,
  type SourceControlApiDto,
} from "../factory/CatalogFactory";

export class HttpCatalogReadGateway
  extends HttpProvider
  implements CatalogReadGateway
{
  async getOverview(signal?: AbortSignal) {
    const dto = await this.getWithResult<CatalogOverviewApiDto>({
      url: CATALOG_API_ROUTES.overview,
      signal,
    });
    return CatalogFactory.fromOverviewApi(dto);
  }

  async listSources(
    { countryCode, step, after }: SourcesFilter & { after: string | null },
    signal?: AbortSignal,
  ) {
    const dto = await this.getWithResult<JobSourcesApiDto>({
      url: CATALOG_API_ROUTES.sources(countryCode, step, after),
      signal,
    });
    return CatalogFactory.fromSourcesApi(dto);
  }

  async getSource(sourceId: string, signal?: AbortSignal) {
    const dto = await this.getWithResult<SourceControlApiDto>({
      url: CATALOG_API_ROUTES.source(sourceId),
      signal,
    });
    return CatalogFactory.fromSourceApi(dto);
  }

  async getMonth(month: string, signal?: AbortSignal) {
    const dto = await this.getWithResult<SearchMonthApiDto>({
      url: CATALOG_API_ROUTES.month(month),
      signal,
    });
    return CatalogFactory.fromMonthApi(dto);
  }

  async searchPostings(
    { countryCode, text }: PostingsFilter,
    signal?: AbortSignal,
  ) {
    const dto = await this.getWithResult<CatalogPostingsApiDto>({
      url: CATALOG_API_ROUTES.postings(countryCode, text),
      signal,
    });
    return CatalogFactory.fromPostingsApi(dto);
  }
}
