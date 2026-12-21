export type OtpChannel = "sms" | "whatsapp";

/** Longueur du code OTP envoyé par SMS ou WhatsApp. */
export const OTP_LENGTH = 6;

/** Le canal choisi s'il est ouvert dans le pays, sinon le premier ouvert. */
export const pickOtpChannel = (
  open: readonly OtpChannel[],
  wanted: OtpChannel,
): OtpChannel => (open.includes(wanted) ? wanted : (open[0] ?? "sms"));
