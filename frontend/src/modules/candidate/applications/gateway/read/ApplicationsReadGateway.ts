import type { Application, MyApplications } from "../../models/Application";
import type { ApplicationDraft } from "../../models/ApplicationMessage";

/** Port de lecture des candidatures : `HttpApplicationsReadGateway`, ou un fake en test. */
export interface ApplicationsReadGateway {
  listMyApplications(signal?: AbortSignal): Promise<MyApplications>;
  getMyApplication(
    applicationId: string,
    signal?: AbortSignal,
  ): Promise<Application>;
  /** UC-090 R4 : sans `tailoredCvId`, le CV global. */
  getApplicationDraft(
    offerId: string,
    tailoredCvId: string | null,
    signal?: AbortSignal,
  ): Promise<ApplicationDraft>;
  getFollowUpDraft(
    applicationId: string,
    signal?: AbortSignal,
  ): Promise<ApplicationDraft>;
}
