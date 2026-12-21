export interface VerifyOtpCommand {
  /** E.164, ex. `+237612345678`. */
  phoneNumber: string;
  code: string;
  referralCode?: string;
}
