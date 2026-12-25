import type { OpenFoundOfferCommand } from "../../usecases/open-found-offer/OpenFoundOfferCommand";
import type { OpenFoundOfferResponse } from "../../usecases/open-found-offer/OpenFoundOfferResponse";
import type { RequestJobSearchCommand } from "../../usecases/request-job-search/RequestJobSearchCommand";
import type { RequestJobSearchResponse } from "../../usecases/request-job-search/RequestJobSearchResponse";

export interface JobSearchesWriteGateway {
  requestJobSearch(
    command: RequestJobSearchCommand,
  ): Promise<RequestJobSearchResponse>;
  openFoundOffer(
    command: OpenFoundOfferCommand,
  ): Promise<OpenFoundOfferResponse>;
}
