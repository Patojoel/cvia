import HttpException from "@/shared/exceptions/HttpException";

import type { ApplicationsReadGateway } from "../../gateway/read/ApplicationsReadGateway";
import type { ApplicationsWriteGateway } from "../../gateway/write/ApplicationsWriteGateway";
import type { Application, MyApplications } from "../../models/Application";
import type { ApplicationDraft } from "../../models/ApplicationMessage";
import type { MyOffer } from "../../models/MyOffer";
import type { WrittenMessage } from "../../models/WrittenMessage";
import type { RequestWrittenMessageCommand } from "../../usecases/request-written-message/RequestWrittenMessageCommand";
import type { RequestWrittenMessageResponse } from "../../usecases/request-written-message/RequestWrittenMessageResponse";
import type { RemoveOfferCommand } from "../../usecases/remove-offer/RemoveOfferCommand";
import type { DeleteApplicationCommand } from "../../usecases/delete-application/DeleteApplicationCommand";
import type { RecordApplicationStepCommand } from "../../usecases/record-application-step/RecordApplicationStepCommand";
import type { SendApplicationCommand } from "../../usecases/send-application/SendApplicationCommand";
import type { SendApplicationResponse } from "../../usecases/send-application/SendApplicationResponse";
import type { SendFollowUpCommand } from "../../usecases/send-follow-up/SendFollowUpCommand";
import type { WriteApplicationNoteCommand } from "../../usecases/write-application-note/WriteApplicationNoteCommand";

const notFound = () =>
  new HttpException({
    status: 404,
    message: "Not Found",
    code: "APPLICATION_NOT_FOUND",
  });

/** Fake écrit à la main : suivi réglable, compteurs d'appels. */
export class FakeApplicationsReadGateway implements ApplicationsReadGateway {
  mine: MyApplications = { sentThisMonth: 0, toSend: [], sent: [] };
  applications = new Map<string, Application>();
  draft: ApplicationDraft = {
    channel: "email",
    recipientEmail: "",
    recipientPhone: "",
    offerUrl: "",
    subject: "Candidature",
    emailBody: "Bonjour",
    whatsAppBody: "Bonjour",
    cvLanguage: "fr",
    hasLetter: false,
  };
  written = new Map<string, WrittenMessage>();

  async getMyWrittenMessage(messageId: string): Promise<WrittenMessage> {
    const message = this.written.get(messageId);
    if (!message) throw notFound();
    return message;
  }

  draftsRead: { offerId: string; tailoredCvId: string | null }[] = [];
  offers: MyOffer[] = [];
  calls = { list: 0, one: 0, offers: 0 };

  async listMyOffers(): Promise<MyOffer[]> {
    this.calls.offers++;
    return this.offers;
  }

  async listMyApplications(): Promise<MyApplications> {
    this.calls.list++;
    return this.mine;
  }

  async getMyApplication(applicationId: string): Promise<Application> {
    this.calls.one++;
    const application = this.applications.get(applicationId);
    if (!application) throw notFound();
    return application;
  }

  async getApplicationDraft(
    offerId: string,
    tailoredCvId: string | null,
  ): Promise<ApplicationDraft> {
    this.draftsRead.push({ offerId, tailoredCvId });
    return this.draft;
  }

  async getFollowUpDraft(): Promise<ApplicationDraft> {
    return this.draft;
  }
}

/** Fake écrit à la main : garde les commandes reçues ; `refuse` fait échouer la suivante. */
export class FakeApplicationsWriteGateway implements ApplicationsWriteGateway {
  sent: SendApplicationCommand[] = [];
  followUps: SendFollowUpCommand[] = [];
  steps: RecordApplicationStepCommand[] = [];
  notes: WriteApplicationNoteCommand[] = [];
  deleted: DeleteApplicationCommand[] = [];
  refuse: Error | null = null;
  writtenRequests: RequestWrittenMessageCommand[] = [];
  removed: string[] = [];

  async removeOffer(command: RemoveOfferCommand): Promise<void> {
    this.check();
    this.removed.push(command.offerId);
  }

  async requestWrittenMessage(
    command: RequestWrittenMessageCommand,
  ): Promise<RequestWrittenMessageResponse> {
    this.check();
    this.writtenRequests.push(command);
    return { messageId: command.messageId, jobId: "job-1", credits: 1 };
  }

  async sendApplication(
    command: SendApplicationCommand,
  ): Promise<SendApplicationResponse> {
    this.check();
    this.sent.push(command);
    return { applicationId: command.applicationId, sendId: command.sendId };
  }

  async sendFollowUp(
    command: SendFollowUpCommand,
  ): Promise<SendApplicationResponse> {
    this.check();
    this.followUps.push(command);
    return { applicationId: command.applicationId, sendId: command.sendId };
  }

  async recordStep(command: RecordApplicationStepCommand): Promise<void> {
    this.check();
    this.steps.push(command);
  }

  async writeNote(command: WriteApplicationNoteCommand): Promise<void> {
    this.check();
    this.notes.push(command);
  }

  async deleteApplication(command: DeleteApplicationCommand): Promise<void> {
    this.check();
    this.deleted.push(command);
  }

  private check() {
    if (this.refuse) throw this.refuse;
  }
}
