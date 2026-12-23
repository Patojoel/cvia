import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { OffersReadGateway } from "../../../gateway/read/OffersReadGateway";
import type { JobOffer, JobOfferMatch } from "../../../models/JobOffer";
import { offersApiRoutes } from "../api-routes/offers-api-routes";
import {
  OffersFactory,
  type JobOfferApiDto,
  type JobOfferMatchApiDto,
} from "../factory/OffersFactory";

export class HttpOffersReadGateway
  extends HttpProvider
  implements OffersReadGateway
{
  async getMyJobOffer(
    offerId: string,
    signal?: AbortSignal,
  ): Promise<JobOffer> {
    const body = await this.getWithResult<JobOfferApiDto>({
      url: offersApiRoutes.myOffer(offerId),
      signal,
    });
    return OffersFactory.fromApi(body);
  }

  async getMyJobOfferMatch(
    offerId: string,
    signal?: AbortSignal,
  ): Promise<JobOfferMatch> {
    const body = await this.getWithResult<JobOfferMatchApiDto>({
      url: offersApiRoutes.myMatch(offerId),
      signal,
    });
    return OffersFactory.matchFromApi(body);
  }
}
