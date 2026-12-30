export type OtpChannel = "sms" | "whatsapp";

/** Nom affiché de chaque canal. */
export const OTP_CHANNEL_LABELS = {
  sms: "auth.phone.channelSms",
  whatsapp: "auth.phone.channelWhatsapp",
} as const satisfies Record<OtpChannel, string>;

/** UC-111 : WhatsApp, sauf si un autre canal est demandé en clair. */
export const toOtpChannel = (value: unknown): OtpChannel =>
  value === "sms" ? "sms" : "whatsapp";

/** Longueur du code de connexion. */
export const OTP_LENGTH = 6;

/** Le canal choisi s'il est ouvert dans le pays, sinon le premier ouvert. */
export const pickOtpChannel = (
  open: readonly OtpChannel[],
  wanted: OtpChannel,
): OtpChannel => (open.includes(wanted) ? wanted : (open[0] ?? "whatsapp"));
