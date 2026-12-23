import HttpException from "@/shared/exceptions/HttpException";

import type { OffersReadGateway } from "../../gateway/read/OffersReadGateway";
import type { JobOffer, JobOfferMatch } from "../../models/JobOffer";

/** Fake écrit à la main : offres et scores réglables, compteurs d'appels. */
export class FakeOffersReadGateway implements OffersReadGateway {
  offers = new Map<string, JobOffer>();
  matches = new Map<string, JobOfferMatch>();
  hasGlobalCv = true;
  calls = { offer: 0, match: 0 };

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

  async getMyJobOfferMatch(offerId: string): Promise<JobOfferMatch> {
    this.calls.match++;
    const match = this.matches.get(offerId);
    if (!this.hasGlobalCv || !match)
      throw new HttpException({
        status: 404,
        message: "Not Found",
        code: this.hasGlobalCv ? "JOB_OFFER_NOT_FOUND" : "GLOBAL_CV_NOT_FOUND",
      });
    return match;
  }
}
