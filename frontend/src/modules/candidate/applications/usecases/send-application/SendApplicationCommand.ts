import type { ApplicationContent } from "../../models/ApplicationMessage";

/** UC-090 : la candidature envoyée. Les ids viennent du front (UUID v7) ; sans CV adapté, c'est le CV global. */
export interface SendApplicationCommand {
  applicationId: string;
  sendId: string;
  offerId: string;
  tailoredCvId: string | null;
  content: ApplicationContent;
}
