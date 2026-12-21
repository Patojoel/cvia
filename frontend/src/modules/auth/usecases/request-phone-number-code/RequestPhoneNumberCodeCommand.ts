import type { OtpChannel } from "../../models/OtpChannel";

/** UC-012 : le numéro à ajouter au compte connecté. Ni langue (celle du compte) ni conditions. */
export interface RequestPhoneNumberCodeCommand {
  countryCode: string;
  nationalNumber: string;
  channel: OtpChannel;
}
