import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type {
  JobSearchesReadGateway,
  JobSearchOptionsQuery,
} from "../../../gateway/read/JobSearchesReadGateway";
import type {
  JobSearch,
  JobSearchOptions,
  JobSearchSummary,
} from "../../../models/JobSearch";
import { jobSearchesApiRoutes } from "../api-routes/job-searches-api-routes";
import {
  JobSearchesFactory,
  type JobSearchApiDto,
  type JobSearchOptionsApiDto,
  type JobSearchSummaryApiDto,
} from "../factory/JobSearchesFactory";

export class HttpJobSearchesReadGateway
  extends HttpProvider
  implements JobSearchesReadGateway
{
  async getJobSearchOptions(
    query: JobSearchOptionsQuery,
    signal?: AbortSignal,
  ): Promise<JobSearchOptions> {
    const body = await this.getWithResult<JobSearchOptionsApiDto>({
      url: jobSearchesApiRoutes.options(
        JobSearchesFactory.toOptionsQuery(query),
      ),
      signal,
    });
    return JobSearchesFactory.optionsFromApi(body);
  }

  async getMyJobSearch(
    searchId: string,
    signal?: AbortSignal,
  ): Promise<JobSearch> {
    const body = await this.getWithResult<JobSearchApiDto>({
      url: jobSearchesApiRoutes.search(searchId),
      signal,
    });
    return JobSearchesFactory.fromApi(body);
  }

  async listMyJobSearches(signal?: AbortSignal): Promise<JobSearchSummary[]> {
    const body = await this.getWithResult<JobSearchSummaryApiDto[]>({
      url: jobSearchesApiRoutes.searches,
      signal,
    });
    return body.map(JobSearchesFactory.summaryFromApi);
  }
}
