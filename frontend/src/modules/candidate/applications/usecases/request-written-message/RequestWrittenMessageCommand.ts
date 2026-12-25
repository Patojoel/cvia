import type { LetterTone } from "../../../cvs/models/CoverLetter";
import type { SendChannel } from "../../models/Application";

/** UC-098 : l'id du message vient du front (UUID v7). */
export interface RequestWrittenMessageCommand {
  messageId: string;
  offerId: string;
  /** `null` : à partir du CV global. */
  tailoredCvId: string | null;
  channel: SendChannel;
  tone: LetterTone;
  /** La même clé renvoyée ne débite qu'une fois. */
  idempotencyKey: string;
}
