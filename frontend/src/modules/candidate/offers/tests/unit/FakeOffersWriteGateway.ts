import type { OffersWriteGateway } from "../../gateway/write/OffersWriteGateway";
import type { CorrectJobOfferSheetCommand } from "../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetCommand";
import type { CorrectJobOfferSheetResponse } from "../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetResponse";
import type { SubmitJobOfferCommand } from "../../usecases/submit-job-offer/SubmitJobOfferCommand";
import type { SubmitJobOfferResponse } from "../../usecases/submit-job-offer/SubmitJobOfferResponse";

/** Fake écrit à la main : garde les commandes reçues, réponses réglables. */
export class FakeOffersWriteGateway implements OffersWriteGateway {
  submitted: SubmitJobOfferCommand[] = [];
  corrections: CorrectJobOfferSheetCommand[] = [];
  submitAnswer: (
    command: SubmitJobOfferCommand,
  ) => Promise<SubmitJobOfferResponse> = async (command) => ({
    offerId: command.offerId,
    jobId: "job-1",
  });

  async submitJobOffer(
    command: SubmitJobOfferCommand,
  ): Promise<SubmitJobOfferResponse> {
    this.submitted.push(command);
    return this.submitAnswer(command);
  }

  async correctJobOfferSheet(
    command: CorrectJobOfferSheetCommand,
  ): Promise<CorrectJobOfferSheetResponse> {
    this.corrections.push(command);
    return {
      offerId: command.offerId,
      version: command.version + 1,
      sheet: command.sheet,
    };
  }
}
