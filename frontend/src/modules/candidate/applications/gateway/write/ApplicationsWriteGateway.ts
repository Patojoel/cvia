import type { RemoveOfferCommand } from "../../usecases/remove-offer/RemoveOfferCommand";
import type { DeleteApplicationCommand } from "../../usecases/delete-application/DeleteApplicationCommand";
import type { RecordApplicationStepCommand } from "../../usecases/record-application-step/RecordApplicationStepCommand";
import type { RequestWrittenMessageCommand } from "../../usecases/request-written-message/RequestWrittenMessageCommand";
import type { RequestWrittenMessageResponse } from "../../usecases/request-written-message/RequestWrittenMessageResponse";
import type { SendApplicationCommand } from "../../usecases/send-application/SendApplicationCommand";
import type { SendApplicationResponse } from "../../usecases/send-application/SendApplicationResponse";
import type { SendFollowUpCommand } from "../../usecases/send-follow-up/SendFollowUpCommand";
import type { WriteApplicationNoteCommand } from "../../usecases/write-application-note/WriteApplicationNoteCommand";

/** Port d'écriture des candidatures. */
export interface ApplicationsWriteGateway {
  /** UC-113 R6 : ni la candidature ni le CV adapté ne sont supprimés. */
  removeOffer(command: RemoveOfferCommand): Promise<void>;
  /** UC-098 : 1 crédit, `Idempotency-Key`. */
  requestWrittenMessage(
    command: RequestWrittenMessageCommand,
  ): Promise<RequestWrittenMessageResponse>;
  sendApplication(
    command: SendApplicationCommand,
  ): Promise<SendApplicationResponse>;
  sendFollowUp(command: SendFollowUpCommand): Promise<SendApplicationResponse>;
  recordStep(command: RecordApplicationStepCommand): Promise<void>;
  writeNote(command: WriteApplicationNoteCommand): Promise<void>;
  deleteApplication(command: DeleteApplicationCommand): Promise<void>;
}
