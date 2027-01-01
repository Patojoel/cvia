import type { OpenFoundOfferCommand } from "../../usecases/open-found-offer/OpenFoundOfferCommand";
import type { OpenFoundOfferResponse } from "../../usecases/open-found-offer/OpenFoundOfferResponse";
import type { RankOffersCommand } from "../../usecases/rank-offers/RankOffersCommand";
import type { RequestJobSearchCommand } from "../../usecases/request-job-search/RequestJobSearchCommand";
import type { RequestJobSearchResponse } from "../../usecases/request-job-search/RequestJobSearchResponse";
import type { SearchElsewhereCommand } from "../../usecases/search-elsewhere/SearchElsewhereCommand";

export interface JobSearchesWriteGateway {
  requestJobSearch(
    command: RequestJobSearchCommand,
  ): Promise<RequestJobSearchResponse>;
  searchElsewhere(command: SearchElsewhereCommand): Promise<void>;
  rankOffers(command: RankOffersCommand): Promise<void>;
  openFoundOffer(
    command: OpenFoundOfferCommand,
  ): Promise<OpenFoundOfferResponse>;
}
