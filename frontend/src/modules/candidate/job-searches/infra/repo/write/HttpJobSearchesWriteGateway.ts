import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { JobSearchesWriteGateway } from "../../../gateway/write/JobSearchesWriteGateway";
import type { OpenFoundOfferCommand } from "../../../usecases/open-found-offer/OpenFoundOfferCommand";
import type { OpenFoundOfferResponse } from "../../../usecases/open-found-offer/OpenFoundOfferResponse";
import type { RankOffersCommand } from "../../../usecases/rank-offers/RankOffersCommand";
import type { RequestJobSearchCommand } from "../../../usecases/request-job-search/RequestJobSearchCommand";
import type { RequestJobSearchResponse } from "../../../usecases/request-job-search/RequestJobSearchResponse";
import type { SearchElsewhereCommand } from "../../../usecases/search-elsewhere/SearchElsewhereCommand";
import { jobSearchesApiRoutes } from "../api-routes/job-searches-api-routes";
import {
  JobSearchesFactory,
  type JobSearchApiDto,
  type OpenFoundOfferApiDto,
  type RequestJobSearchApiRequest,
} from "../factory/JobSearchesFactory";

export class HttpJobSearchesWriteGateway
  extends HttpProvider
  implements JobSearchesWriteGateway
{
  async requestJobSearch(
    command: RequestJobSearchCommand,
  ): Promise<RequestJobSearchResponse> {
    const body = await this.postWithResult<
      JobSearchApiDto,
      RequestJobSearchApiRequest
    >({
      url: jobSearchesApiRoutes.searches,
      command: JobSearchesFactory.toRequestApi(command),
      idempotencyKey: command.idempotencyKey,
    });
    return JobSearchesFactory.requestedFromApi(body, command.searchId);
  }

  async searchElsewhere({
    searchId,
    idempotencyKey,
  }: SearchElsewhereCommand): Promise<void> {
    await this.postWithResult<unknown>({
      url: jobSearchesApiRoutes.elsewhere(searchId),
      command: {},
      idempotencyKey,
    });
  }

  async rankOffers({
    searchId,
    idempotencyKey,
  }: RankOffersCommand): Promise<void> {
    await this.postWithResult<unknown>({
      url: jobSearchesApiRoutes.ranking(searchId),
      command: {},
      idempotencyKey,
    });
  }

  async openFoundOffer(
    command: OpenFoundOfferCommand,
  ): Promise<OpenFoundOfferResponse> {
    const body = await this.postWithResult<OpenFoundOfferApiDto>({
      url: jobSearchesApiRoutes.openOffer(command.searchId, command.resultId),
      command: {},
    });
    return JobSearchesFactory.openedFromApi(body);
  }
}
