import type { CorrectJobOfferSheetCommand } from "../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetCommand";
import type { CorrectJobOfferSheetResponse } from "../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetResponse";
import type { SubmitJobOfferCommand } from "../../usecases/submit-job-offer/SubmitJobOfferCommand";
import type { SubmitJobOfferResponse } from "../../usecases/submit-job-offer/SubmitJobOfferResponse";

/** Port d'écriture des offres. */
export interface OffersWriteGateway {
  submitJobOffer(
    command: SubmitJobOfferCommand,
  ): Promise<SubmitJobOfferResponse>;
  correctJobOfferSheet(
    command: CorrectJobOfferSheetCommand,
  ): Promise<CorrectJobOfferSheetResponse>;
}
