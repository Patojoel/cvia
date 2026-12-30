import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { ApplicationsReadGateway } from "../../../gateway/read/ApplicationsReadGateway";
import type { Application, MyApplications } from "../../../models/Application";
import type { ApplicationDraft } from "../../../models/ApplicationMessage";
import type { MyOffer } from "../../../models/MyOffer";
import type { WrittenMessage } from "../../../models/WrittenMessage";
import { applicationsApiRoutes } from "../api-routes/applications-api-routes";
import {
  ApplicationsFactory,
  type ApplicationApiDto,
  type ApplicationDraftApiDto,
  type MyApplicationsApiDto,
  type MyOfferApiDto,
  type WrittenMessageApiDto,
} from "../factory/ApplicationsFactory";

export class HttpApplicationsReadGateway
  extends HttpProvider
  implements ApplicationsReadGateway
{
  async listMyOffers(signal?: AbortSignal): Promise<MyOffer[]> {
    const body = await this.getWithResult<MyOfferApiDto[]>({
      url: applicationsApiRoutes.offers,
      signal,
    });
    return body.map(ApplicationsFactory.offerFromApi);
  }

  async listMyApplications(signal?: AbortSignal): Promise<MyApplications> {
    const body = await this.getWithResult<MyApplicationsApiDto>({
      url: applicationsApiRoutes.mine,
      signal,
    });
    return ApplicationsFactory.listFromApi(body);
  }

  async getMyApplication(
    applicationId: string,
    signal?: AbortSignal,
  ): Promise<Application> {
    const body = await this.getWithResult<ApplicationApiDto>({
      url: applicationsApiRoutes.one(applicationId),
      signal,
    });
    return ApplicationsFactory.fromApi(body);
  }

  getApplicationDraft(
    offerId: string,
    tailoredCvId: string | null,
    signal?: AbortSignal,
  ): Promise<ApplicationDraft> {
    return this.draft(
      applicationsApiRoutes.draft(offerId, tailoredCvId),
      signal,
    );
  }

  async getMyWrittenMessage(
    messageId: string,
    signal?: AbortSignal,
  ): Promise<WrittenMessage> {
    const body = await this.getWithResult<WrittenMessageApiDto>({
      url: applicationsApiRoutes.writtenMessage(messageId),
      signal,
    });
    return ApplicationsFactory.writtenMessageFromApi(body);
  }

  getFollowUpDraft(
    applicationId: string,
    signal?: AbortSignal,
  ): Promise<ApplicationDraft> {
    return this.draft(
      applicationsApiRoutes.followUpDraft(applicationId),
      signal,
    );
  }

  private async draft(
    url: string,
    signal?: AbortSignal,
  ): Promise<ApplicationDraft> {
    const body = await this.getWithResult<ApplicationDraftApiDto>({
      url,
      signal,
    });
    return ApplicationsFactory.draftFromApi(body);
  }
}
