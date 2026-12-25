import type { JobOffer } from "../../models/JobOffer";

/** Port de lecture des offres : `HttpOffersReadGateway`, ou un fake en test. */
export interface OffersReadGateway {
  /** UC-050 : l'offre, en lecture, prête ou en échec ; `notFound` si elle n'est pas au compte. */
  getMyJobOffer(offerId: string, signal?: AbortSignal): Promise<JobOffer>;
}
