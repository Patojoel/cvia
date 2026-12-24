import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { ApplicationsReadGateway } from "../../../gateway/read/ApplicationsReadGateway";
import type { Application, MyApplications } from "../../../models/Application";
import type { ApplicationDraft } from "../../../models/ApplicationMessage";
import { applicationsApiRoutes } from "../api-routes/applications-api-routes";
import {
  ApplicationsFactory,
  type ApplicationApiDto,
  type ApplicationDraftApiDto,
  type MyApplicationsApiDto,
} from "../factory/ApplicationsFactory";

export class HttpApplicationsReadGateway
  extends HttpProvider
  implements ApplicationsReadGateway
{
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
