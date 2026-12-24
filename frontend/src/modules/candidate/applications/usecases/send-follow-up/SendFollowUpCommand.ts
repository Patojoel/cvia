import type { ApplicationContent } from "../../models/ApplicationMessage";

/** UC-092 : relancer l'employeur, avec le même CV. */
export interface SendFollowUpCommand {
  applicationId: string;
  sendId: string;
  content: ApplicationContent;
}
