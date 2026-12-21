import type { OtpChannel } from "../../models/OtpChannel";
import type { UiLanguage } from "../../models/UiLanguage";

export interface RequestOtpCommand {
  countryCode: string;
  nationalNumber: string;
  channel: OtpChannel;
  uiLanguage: UiLanguage;
  termsVersion: string;
}
