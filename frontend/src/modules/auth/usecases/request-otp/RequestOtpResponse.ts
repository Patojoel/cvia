import type { OtpChannel } from "../../models/OtpChannel";

export interface RequestOtpResponse {
  channel: OtpChannel;
  expiresInSeconds: number;
  resendAfterSeconds: number;
}
