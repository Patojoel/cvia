import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { TailoredCvsReadGateway } from "../../../gateway/read/TailoredCvsReadGateway";
import type { CoverLetter } from "../../../models/CoverLetter";
import type { CvVersion } from "../../../models/CvVersion";
import type { OfferComparison } from "../../../models/OfferComparison";
import type { TailoredCv, TailoredCvCard } from "../../../models/TailoredCv";
import type { TailoredCvScore } from "../../../models/scores";
import { cvsApiRoutes } from "../api-routes/cvs-api-routes";
import {
  TailoredCvsFactory,
  type CoverLetterApiDto,
  type CvVersionApiDto,
  type OfferComparisonApiDto,
  type TailoredCvApiDto,
  type TailoredCvScoreApiDto,
  type TailoredCvCardApiDto,
} from "../factory/TailoredCvsFactory";

export class HttpTailoredCvsReadGateway
  extends HttpProvider
  implements TailoredCvsReadGateway
{
  async getMyTailoredCv(id: string, signal?: AbortSignal): Promise<TailoredCv> {
    const body = await this.getWithResult<TailoredCvApiDto>({
      url: cvsApiRoutes.myTailoredCv(id),
      signal,
    });
    return TailoredCvsFactory.fromApi(body);
  }

  async listMyTailoredCvs(signal?: AbortSignal): Promise<TailoredCvCard[]> {
    const body = await this.getWithResult<TailoredCvCardApiDto[]>({
      url: cvsApiRoutes.tailoredCvs,
      signal,
    });
    return body.map(TailoredCvsFactory.cardFromApi);
  }

  async getMyCoverLetter(
    id: string,
    signal?: AbortSignal,
  ): Promise<CoverLetter> {
    const body = await this.getWithResult<CoverLetterApiDto>({
      url: cvsApiRoutes.myCoverLetter(id),
      signal,
    });
    return TailoredCvsFactory.letterFromApi(body);
  }

  async listMyVersions(
    id: string,
    letter: boolean,
    signal?: AbortSignal,
  ): Promise<CvVersion[]> {
    const body = await this.getWithResult<CvVersionApiDto[]>({
      url: letter
        ? cvsApiRoutes.myCoverLetterVersions(id)
        : cvsApiRoutes.myTailoredCvVersions(id),
      signal,
    });
    return body.map(TailoredCvsFactory.versionFromApi);
  }

  async getMyTailoredCvScore(
    tailoredCvId: string,
    signal?: AbortSignal,
  ): Promise<TailoredCvScore> {
    const body = await this.getWithResult<TailoredCvScoreApiDto>({
      url: cvsApiRoutes.myTailoredCvScore(tailoredCvId),
      signal,
    });
    return TailoredCvsFactory.scoreFromApi(body);
  }

  async getMyOfferComparison(
    offerId: string,
    signal?: AbortSignal,
  ): Promise<OfferComparison> {
    const body = await this.getWithResult<OfferComparisonApiDto>({
      url: cvsApiRoutes.offerComparison(offerId),
      signal,
    });
    return TailoredCvsFactory.comparisonFromApi(body);
  }

  async listMyTailoredCvUpdates(
    signal?: AbortSignal,
  ): Promise<TailoredCvCard[]> {
    const body = await this.getWithResult<TailoredCvCardApiDto[]>({
      url: cvsApiRoutes.tailoredCvUpdates,
      signal,
    });
    return body.map(TailoredCvsFactory.cardFromApi);
  }
}
