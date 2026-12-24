import type { DeleteApplicationCommand } from "../../usecases/delete-application/DeleteApplicationCommand";
import type { RecordApplicationStepCommand } from "../../usecases/record-application-step/RecordApplicationStepCommand";
import type { SendApplicationCommand } from "../../usecases/send-application/SendApplicationCommand";
import type { SendApplicationResponse } from "../../usecases/send-application/SendApplicationResponse";
import type { SendFollowUpCommand } from "../../usecases/send-follow-up/SendFollowUpCommand";
import type { WriteApplicationNoteCommand } from "../../usecases/write-application-note/WriteApplicationNoteCommand";

/** Port d'écriture des candidatures. */
export interface ApplicationsWriteGateway {
  sendApplication(
    command: SendApplicationCommand,
  ): Promise<SendApplicationResponse>;
  sendFollowUp(command: SendFollowUpCommand): Promise<SendApplicationResponse>;
  recordStep(command: RecordApplicationStepCommand): Promise<void>;
  writeNote(command: WriteApplicationNoteCommand): Promise<void>;
  deleteApplication(command: DeleteApplicationCommand): Promise<void>;
}
