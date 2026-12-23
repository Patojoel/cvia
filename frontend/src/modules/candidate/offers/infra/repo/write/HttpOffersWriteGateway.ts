import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { OffersWriteGateway } from "../../../gateway/write/OffersWriteGateway";
import type { CorrectJobOfferSheetCommand } from "../../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetCommand";
import type { CorrectJobOfferSheetResponse } from "../../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetResponse";
import type { SubmitJobOfferCommand } from "../../../usecases/submit-job-offer/SubmitJobOfferCommand";
import type { SubmitJobOfferResponse } from "../../../usecases/submit-job-offer/SubmitJobOfferResponse";
import { offersApiRoutes } from "../api-routes/offers-api-routes";
import {
  OffersFactory,
  type CorrectJobOfferSheetApiDto,
  type CorrectJobOfferSheetApiRequest,
  type SubmitJobOfferApiDto,
  type SubmitJobOfferLinkApiRequest,
  type SubmitJobOfferTextApiRequest,
} from "../factory/OffersFactory";

export class HttpOffersWriteGateway
  extends HttpProvider
  implements OffersWriteGateway
{
  async submitJobOffer(
    command: SubmitJobOfferCommand,
  ): Promise<SubmitJobOfferResponse> {
    const body = await this.submit(command);
    return { offerId: body.offerId, jobId: body.jobId };
  }

  async correctJobOfferSheet(
    command: CorrectJobOfferSheetCommand,
  ): Promise<CorrectJobOfferSheetResponse> {
    const body = await this.putWithResult<
      CorrectJobOfferSheetApiDto,
      CorrectJobOfferSheetApiRequest
    >({
      url: offersApiRoutes.mySheet(command.offerId),
      command: OffersFactory.toCorrectApi(command),
    });
    return OffersFactory.correctedFromApi(body);
  }

  private submit(
    command: SubmitJobOfferCommand,
  ): Promise<SubmitJobOfferApiDto> {
    switch (command.source) {
      case "text":
        return this.postWithResult<
          SubmitJobOfferApiDto,
          SubmitJobOfferTextApiRequest
        >({
          url: offersApiRoutes.texts,
          command: { id: command.offerId, text: command.text },
        });
      case "link":
        return this.postWithResult<
          SubmitJobOfferApiDto,
          SubmitJobOfferLinkApiRequest
        >({
          url: offersApiRoutes.links,
          command: { id: command.offerId, url: command.url.trim() },
        });
      case "image": {
        const data = new FormData();
        data.append("id", command.offerId);
        data.append("image", command.image, command.fileName);
        return this.postFileWithResult<SubmitJobOfferApiDto>({
          url: offersApiRoutes.images,
          data,
        });
      }
    }
  }
}
