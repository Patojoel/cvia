import type { OtpChannel } from "../../models/OtpChannel";

/** UC-010 : le code part sur le numéro du compte connecté ; seul le canal se choisit. */
export interface RequestAccountDeletionCodeCommand {
  channel: OtpChannel;
}
