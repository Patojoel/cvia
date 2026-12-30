import type { Application, MyApplications } from "../../models/Application";
import type { ApplicationDraft } from "../../models/ApplicationMessage";
import type { MyOffer } from "../../models/MyOffer";
import type { WrittenMessage } from "../../models/WrittenMessage";

/** Port de lecture des candidatures : `HttpApplicationsReadGateway`, ou un fake en test. */
export interface ApplicationsReadGateway {
  /** UC-113 : tout le tableau d'un coup (500 offres au plus). */
  listMyOffers(signal?: AbortSignal): Promise<MyOffer[]>;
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
  /** UC-098 : un message écrit, ou en cours d'écriture. */
  getMyWrittenMessage(
    messageId: string,
    signal?: AbortSignal,
  ): Promise<WrittenMessage>;
  getFollowUpDraft(
    applicationId: string,
    signal?: AbortSignal,
  ): Promise<ApplicationDraft>;
}
