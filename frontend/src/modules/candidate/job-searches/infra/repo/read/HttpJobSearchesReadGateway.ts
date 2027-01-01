import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type {
  JobSearchesReadGateway,
  JobSearchOptionsQuery,
  SearchCountQuery,
} from "../../../gateway/read/JobSearchesReadGateway";
import type {
  JobSearch,
  JobSearchOptions,
  JobSearchSummary,
} from "../../../models/JobSearch";
import type { SearchCount } from "../../../models/SearchCount";
import { jobSearchesApiRoutes } from "../api-routes/job-searches-api-routes";
import {
  JobSearchesFactory,
  type CountJobSearchApiRequest,
  type JobSearchApiDto,
  type JobSearchCountApiDto,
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

  async countOffers(
    query: SearchCountQuery,
    signal?: AbortSignal,
  ): Promise<SearchCount> {
    const body = await this.postWithResult<
      JobSearchCountApiDto,
      CountJobSearchApiRequest
    >({
      url: jobSearchesApiRoutes.count,
      command: JobSearchesFactory.toCountApi(query),
      signal,
    });
    return JobSearchesFactory.countFromApi(body);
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
