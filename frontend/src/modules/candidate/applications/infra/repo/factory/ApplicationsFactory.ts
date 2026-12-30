import type { components } from "@/shared/api/openapi";

import {
  APPLICATION_STAGES,
  SEND_CHANNELS,
  type Application,
  type ApplicationChannel,
  type ApplicationStage,
  type MyApplications,
  type SendChannel,
} from "../../../models/Application";
import {
  internationalPhone,
  type ApplicationContent,
  type ApplicationDraft,
  type ApplicationMessages,
} from "../../../models/ApplicationMessage";
import type { MyOffer } from "../../../models/MyOffer";
import type { WrittenMessage } from "../../../models/WrittenMessage";
import type { RecordApplicationStepCommand } from "../../../usecases/record-application-step/RecordApplicationStepCommand";
import type { RequestWrittenMessageCommand } from "../../../usecases/request-written-message/RequestWrittenMessageCommand";
import type { SendApplicationCommand } from "../../../usecases/send-application/SendApplicationCommand";
import type { SendFollowUpCommand } from "../../../usecases/send-follow-up/SendFollowUpCommand";

type Schemas = components["schemas"];
export type MyOfferApiDto = Schemas["MyOfferReadModel"];
export type MyApplicationsApiDto = Schemas["ApplicationsReadModel"];
export type ApplicationApiDto = Schemas["ApplicationReadModel"];
export type ApplicationDraftApiDto = Schemas["ApplicationDraftReadModel"];
export type ApplicationSentApiDto = Schemas["ApplicationSentResponse"];
export type WrittenMessageApiDto = Schemas["WrittenMessageReadModel"];
export type RequestWrittenMessageApiRequest =
  Schemas["RequestWrittenMessageRequest"];
export type RequestWrittenMessageApiDto =
  Schemas["RequestWrittenMessageResponse"];
export type SendApplicationApiRequest = Schemas["SendApplicationRequest"];
export type SendFollowUpApiRequest = Schemas["SendFollowUpRequest"];
export type RecordStepApiRequest = Schemas["RecordApplicationStepRequest"];
export type WriteNoteApiRequest = Schemas["WriteApplicationNoteRequest"];

const stageOf = (stage: string): ApplicationStage =>
  APPLICATION_STAGES.find((known) => known === stage) ?? "sent";

const originOf = (origin: string): MyOffer["origin"] =>
  origin === "search" || origin === "alert" ? origin : "own";

const stepOf = (step: string): MyOffer["step"] =>
  step === "to_send" || step === "sent" || step === "answered" ? step : "new";

const sendChannelOf = (channel: string): SendChannel =>
  SEND_CHANNELS.find((known) => known === channel) ?? "email";

const channelOf = (channel: string): ApplicationChannel =>
  channel === "site" ? channel : sendChannelOf(channel);

/** Un numéro s'envoie sans espaces ; un message WhatsApp n'a pas d'objet. */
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
  offerFromApi(dto: MyOfferApiDto): MyOffer {
    return {
      id: dto.id,
      origin: originOf(dto.origin),
      searchId: dto.searchId,
      isOpened: dto.isOpened,
      title: dto.title,
      company: dto.company,
      location: dto.location,
      countryCode: dto.countryCode,
      isRemote: dto.isRemote,
      postedOn: dto.postedOn,
      deadline: dto.deadline,
      addedAt: dto.addedAt,
      reason: dto.reason,
      step: stepOf(dto.step),
      tailoredCvId: dto.tailoredCvId,
      application: dto.application && {
        id: dto.application.id,
        stage: stageOf(dto.application.stage),
        interviewAt: dto.application.interviewAt,
        lastSentAt: dto.application.lastSentAt,
        isFollowUpDue: dto.application.isFollowUpDue,
      },
    };
  },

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
      channel: sendChannelOf(dto.channel),
      cvLanguage: dto.cvLanguage === "en" ? "en" : "fr",
    };
  },

  /** Les deux messages à relire ; un numéro national reçoit l'indicatif du pays. */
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
    };
  },

  writtenMessageFromApi(dto: WrittenMessageApiDto): WrittenMessage {
    return {
      id: dto.id,
      offerId: dto.offerId,
      channel: sendChannelOf(dto.channel),
      status:
        dto.status === "ready" || dto.status === "failed"
          ? dto.status
          : "writing",
      errorCode: dto.errorCode,
      subject: dto.subject ?? "",
      body: dto.body ?? "",
    };
  },

  toWrittenMessageApi(
    command: RequestWrittenMessageCommand,
  ): RequestWrittenMessageApiRequest {
    return {
      id: command.messageId,
      tailoredCvId: command.tailoredCvId,
      channel: command.channel,
      tone: command.tone,
    };
  },

  toSendApi(command: SendApplicationCommand): SendApplicationApiRequest {
    return {
      id: command.applicationId,
      sendId: command.sendId,
      offerId: command.offerId,
      tailoredCvId: command.tailoredCvId,
      ...contentToApi(command.content),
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
