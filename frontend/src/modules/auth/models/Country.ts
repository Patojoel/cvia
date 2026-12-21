import type { OtpChannel } from "./OtpChannel";
import type { UiLanguage } from "./UiLanguage";

/** Pays ouvert à l'inscription, paramétré en base (`GET /countries`). */
export interface Country {
  code: string;
  dialCode: string;
  nationalNumberLength: number;
  otpChannels: OtpChannel[];
  defaultLanguage: UiLanguage;
}
