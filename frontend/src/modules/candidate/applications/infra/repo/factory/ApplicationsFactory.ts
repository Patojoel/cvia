import type { components } from "@/shared/api/openapi";

import {
  APPLICATION_CHANNELS,
  APPLICATION_STAGES,
  type Application,
  type ApplicationChannel,
  type ApplicationStage,
  type MyApplications,
} from "../../../models/Application";
import {
  internationalPhone,
  type ApplicationContent,
  type ApplicationDraft,
  type ApplicationMessages,
} from "../../../models/ApplicationMessage";
import type { RecordApplicationStepCommand } from "../../../usecases/record-application-step/RecordApplicationStepCommand";
import type { SendApplicationCommand } from "../../../usecases/send-application/SendApplicationCommand";
import type { SendFollowUpCommand } from "../../../usecases/send-follow-up/SendFollowUpCommand";

type Schemas = components["schemas"];
export type MyApplicationsApiDto = Schemas["ApplicationsReadModel"];
export type ApplicationApiDto = Schemas["ApplicationReadModel"];
export type ApplicationDraftApiDto = Schemas["ApplicationDraftReadModel"];
export type ApplicationSentApiDto = Schemas["ApplicationSentResponse"];
export type SendApplicationApiRequest = Schemas["SendApplicationRequest"];
export type SendFollowUpApiRequest = Schemas["SendFollowUpRequest"];
export type RecordStepApiRequest = Schemas["RecordApplicationStepRequest"];
export type WriteNoteApiRequest = Schemas["WriteApplicationNoteRequest"];

const stageOf = (stage: string): ApplicationStage =>
  APPLICATION_STAGES.find((known) => known === stage) ?? "sent";

const channelOf = (channel: string): ApplicationChannel =>
  APPLICATION_CHANNELS.find((known) => known === channel) ?? "email";

/** Le destinataire d'un numéro s'envoie sans espaces ; un site n'a pas d'objet. */
const contentToApi = ({ channel, ...content }: ApplicationContent) => ({
  channel,
  recipient:
    channel === "whatsapp"
      ? internationalPhone(content.recipient, "")
      : content.recipient.trim(),
  subject: channel === "email" ? content.subject.trim() : "",
  body: content.body.trim(),
});

/** Toutes les conversions du module ; une valeur inconnue de l'API devient une valeur sûre. */
export const ApplicationsFactory = {
  listFromApi(dto: MyApplicationsApiDto): MyApplications {
    return {
      sentThisMonth: dto.sentThisMonth,
      toSend: dto.toSend.map((item) => ({
        offerId: item.offerId,
        tailoredCvId: item.tailoredCvId,
        title: item.title,
        company: item.company,
        deadline: item.deadline,
      })),
      sent: dto.sent.map((card) => ({
        id: card.id,
        offerId: card.offerId,
        title: card.title,
        company: card.company,
        stage: stageOf(card.stage),
        interviewAt: card.interviewAt,
        sends: card.sends,
        lastSentAt: card.lastSentAt,
        isFollowUpDue: card.isFollowUpDue,
      })),
    };
  },

  fromApi(dto: ApplicationApiDto): Application {
    return {
      id: dto.id,
      offerId: dto.offerId,
      tailoredCvId: dto.tailoredCvId,
      title: dto.title,
      company: dto.company,
      location: dto.location,
      stage: stageOf(dto.stage),
      interviewAt: dto.interviewAt,
      isFollowUpDue: dto.isFollowUpDue,
      canFollowUp: dto.canFollowUp,
      note: dto.note,
      version: dto.version,
      sends: dto.sends.map((send) => ({
        ...send,
        channel: channelOf(send.channel),
      })),
    };
  },

  draftFromApi(dto: ApplicationDraftApiDto): ApplicationDraft {
    return {
      ...dto,
      channel: channelOf(dto.channel),
      cvLanguage: dto.cvLanguage === "en" ? "en" : "fr",
    };
  },

  /** Les trois messages à relire ; un numéro national reçoit l'indicatif du pays. */
  toMessages(draft: ApplicationDraft, dialCode: string): ApplicationMessages {
    return {
      email: {
        recipient: draft.recipientEmail,
        subject: draft.subject,
        body: draft.emailBody,
      },
      whatsapp: {
        recipient: internationalPhone(draft.recipientPhone, dialCode),
        subject: "",
        body: draft.whatsAppBody,
      },
      site: { recipient: draft.offerUrl, subject: "", body: draft.emailBody },
    };
  },

  toSendApi(command: SendApplicationCommand): SendApplicationApiRequest {
    return {
      id: command.applicationId,
      sendId: command.sendId,
      offerId: command.offerId,
      tailoredCvId: command.tailoredCvId,
      ...contentToApi(command.content),
      withLetter: command.withLetter && command.content.channel === "email",
    };
  },

  toFollowUpApi(command: SendFollowUpCommand): SendFollowUpApiRequest {
    return { sendId: command.sendId, ...contentToApi(command.content) };
  },

  toStepApi(command: RecordApplicationStepCommand): RecordStepApiRequest {
    return {
      id: command.stepId,
      step: command.step,
      occursAt: command.occursAt,
    };
  },
};
