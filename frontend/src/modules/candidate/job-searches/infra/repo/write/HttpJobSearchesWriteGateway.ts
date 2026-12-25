import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { JobSearchesWriteGateway } from "../../../gateway/write/JobSearchesWriteGateway";
import type { OpenFoundOfferCommand } from "../../../usecases/open-found-offer/OpenFoundOfferCommand";
import type { OpenFoundOfferResponse } from "../../../usecases/open-found-offer/OpenFoundOfferResponse";
import type { RequestJobSearchCommand } from "../../../usecases/request-job-search/RequestJobSearchCommand";
import type { RequestJobSearchResponse } from "../../../usecases/request-job-search/RequestJobSearchResponse";
import { jobSearchesApiRoutes } from "../api-routes/job-searches-api-routes";
import {
  JobSearchesFactory,
  type OpenFoundOfferApiDto,
  type RequestJobSearchApiDto,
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
      RequestJobSearchApiDto,
      RequestJobSearchApiRequest
    >({
      url: jobSearchesApiRoutes.searches,
      command: JobSearchesFactory.toRequestApi(command),
      idempotencyKey: command.idempotencyKey,
    });
    return JobSearchesFactory.requestedFromApi(body);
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
