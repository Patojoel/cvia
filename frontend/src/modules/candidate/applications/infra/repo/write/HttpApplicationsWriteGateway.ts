import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { ApplicationsWriteGateway } from "../../../gateway/write/ApplicationsWriteGateway";
import type { RemoveOfferCommand } from "../../../usecases/remove-offer/RemoveOfferCommand";
import type { DeleteApplicationCommand } from "../../../usecases/delete-application/DeleteApplicationCommand";
import type { RecordApplicationStepCommand } from "../../../usecases/record-application-step/RecordApplicationStepCommand";
import type { RequestWrittenMessageCommand } from "../../../usecases/request-written-message/RequestWrittenMessageCommand";
import type { RequestWrittenMessageResponse } from "../../../usecases/request-written-message/RequestWrittenMessageResponse";
import type { SendApplicationCommand } from "../../../usecases/send-application/SendApplicationCommand";
import type { SendApplicationResponse } from "../../../usecases/send-application/SendApplicationResponse";
import type { SendFollowUpCommand } from "../../../usecases/send-follow-up/SendFollowUpCommand";
import type { WriteApplicationNoteCommand } from "../../../usecases/write-application-note/WriteApplicationNoteCommand";
import { applicationsApiRoutes } from "../api-routes/applications-api-routes";
import {
  ApplicationsFactory,
  type ApplicationSentApiDto,
  type RecordStepApiRequest,
  type RequestWrittenMessageApiDto,
  type RequestWrittenMessageApiRequest,
  type SendApplicationApiRequest,
  type SendFollowUpApiRequest,
  type WriteNoteApiRequest,
} from "../factory/ApplicationsFactory";

export class HttpApplicationsWriteGateway
  extends HttpProvider
  implements ApplicationsWriteGateway
{
  removeOffer(command: RemoveOfferCommand): Promise<void> {
    return this.deleteWithResult({
      url: applicationsApiRoutes.offer(command.offerId),
    });
  }

  requestWrittenMessage(
    command: RequestWrittenMessageCommand,
  ): Promise<RequestWrittenMessageResponse> {
    return this.postWithResult<
      RequestWrittenMessageApiDto,
      RequestWrittenMessageApiRequest
    >({
      url: applicationsApiRoutes.writtenMessages(command.offerId),
      command: ApplicationsFactory.toWrittenMessageApi(command),
      idempotencyKey: command.idempotencyKey,
    });
  }

  sendApplication(
    command: SendApplicationCommand,
  ): Promise<SendApplicationResponse> {
    return this.postWithResult<
      ApplicationSentApiDto,
      SendApplicationApiRequest
    >({
      url: applicationsApiRoutes.mine,
      command: ApplicationsFactory.toSendApi(command),
    });
  }

  sendFollowUp(command: SendFollowUpCommand): Promise<SendApplicationResponse> {
    return this.postWithResult<ApplicationSentApiDto, SendFollowUpApiRequest>({
      url: applicationsApiRoutes.followUps(command.applicationId),
      command: ApplicationsFactory.toFollowUpApi(command),
    });
  }

  async recordStep(command: RecordApplicationStepCommand): Promise<void> {
    await this.postWithResult<unknown, RecordStepApiRequest>({
      url: applicationsApiRoutes.steps(command.applicationId),
      command: ApplicationsFactory.toStepApi(command),
    });
  }

  async writeNote(command: WriteApplicationNoteCommand): Promise<void> {
    await this.putWithResult<unknown, WriteNoteApiRequest>({
      url: applicationsApiRoutes.note(command.applicationId),
      command: { version: command.version, note: command.note },
    });
  }

  deleteApplication(command: DeleteApplicationCommand): Promise<void> {
    return this.deleteWithResult({
      url: applicationsApiRoutes.one(command.applicationId),
    });
  }
}
