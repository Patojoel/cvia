import type { SendChannel } from "./Application";

/** UC-098 R1 : le prix d'un message, rendu en cas d'échec. */
export const WRITTEN_MESSAGE_COST = 1;
export const WRITTEN_MESSAGE_POLL_MS = 2000;

export type WrittenMessageStatus = "writing" | "ready" | "failed";

/** Un message écrit pour l'offre ; `subject` vide pour WhatsApp. */
export interface WrittenMessage {
  id: string;
  offerId: string;
  channel: SendChannel;
  status: WrittenMessageStatus;
  errorCode: string | null;
  subject: string;
  body: string;
}

/** Le message se relit tant qu'il s'écrit. */
export const writtenMessagePollingInterval = (
  status: WrittenMessageStatus | undefined,
): number =>
  status === undefined || status === "writing" ? WRITTEN_MESSAGE_POLL_MS : 0;

/** Le candidat a-t-il retouché à la main le message proposé ? */
export const isMessageEdited = (
  channel: SendChannel,
  current: { subject: string; body: string },
  proposed: { subject: string; body: string },
): boolean =>
  current.body !== proposed.body ||
  (channel === "email" && current.subject !== proposed.subject);
