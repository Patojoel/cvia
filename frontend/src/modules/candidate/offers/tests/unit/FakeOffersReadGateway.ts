import HttpException from "@/shared/exceptions/HttpException";

import type { OffersReadGateway } from "../../gateway/read/OffersReadGateway";
import type { JobOffer } from "../../models/JobOffer";

/** Fake écrit à la main : offres réglables, compteurs d'appels. */
export class FakeOffersReadGateway implements OffersReadGateway {
  offers = new Map<string, JobOffer>();
  calls = { offer: 0 };

  async getMyJobOffer(offerId: string): Promise<JobOffer> {
    this.calls.offer++;
    const offer = this.offers.get(offerId);
    if (!offer)
      throw new HttpException({
        status: 404,
        message: "Not Found",
        code: "JOB_OFFER_NOT_FOUND",
      });
    return offer;
  }
}
