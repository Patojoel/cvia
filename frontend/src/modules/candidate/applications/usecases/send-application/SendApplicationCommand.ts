import type { ApplicationContent } from "../../models/ApplicationMessage";

/** UC-090 : postuler. Les ids viennent du front (UUID v7) ; sans CV adapté, le CV global part. */
export interface SendApplicationCommand {
  applicationId: string;
  sendId: string;
  offerId: string;
  tailoredCvId: string | null;
  content: ApplicationContent;
  withLetter: boolean;
}
