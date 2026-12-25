import type { SendChannel } from "./Application";

export const SUBJECT_MAX = 150;
export const BODY_MAX = 4000;

/**
 * Le message proposé, à relire, et ce que l'annonce dit pour joindre
 * l'employeur. `offerUrl` : sa page, pour y chercher un contact.
 */
export interface ApplicationDraft {
  channel: SendChannel;
  recipientEmail: string;
  recipientPhone: string;
  offerUrl: string;
  subject: string;
  emailBody: string;
  whatsAppBody: string;
  cvLanguage: "fr" | "en";
  hasLetter: boolean;
}

/** Ce que le candidat écrit pour une manière d'envoyer. */
export interface ApplicationMessage {
  recipient: string;
  subject: string;
  body: string;
}

export type ApplicationMessages = Record<SendChannel, ApplicationMessage>;

/** Un envoi prêt : la manière, le destinataire et le texte. */
export interface ApplicationContent extends ApplicationMessage {
  channel: SendChannel;
}

const EMAIL =
  /^[a-z0-9._%+'-]{1,64}@[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$/i;
const PHONE = /^\+[1-9][0-9]{7,14}$/;
const LINK = /^https?:\/\/[^\s]+\.[^\s]+$/i;

/** Un numéro sans espaces ; l'indicatif du pays complète un numéro national. */
export const internationalPhone = (phone: string, dialCode: string): string => {
  const digits = phone.replace(/[\s.\-()\u00A0]/g, "").replace(/^00/, "+");
  if (digits === "" || digits.startsWith("+") || !dialCode) return digits;
  const national = digits.replace(/^0+/, "");
  const country = dialCode.replace("+", "");
  return national.startsWith(country) && national.length > 10
    ? `+${national}`
    : `+${country}${national}`;
};

/** UC-090 R5 : un seul destinataire ; il peut manquer par WhatsApp. */
export const isRecipientValid = (
  channel: SendChannel,
  recipient: string,
): boolean => {
  const value = recipient.trim();
  return channel === "email"
    ? value.length <= 254 && EMAIL.test(value)
    : value === "" || PHONE.test(internationalPhone(value, ""));
};

export const isMessageComplete = ({
  channel,
  recipient,
  subject,
  body,
}: ApplicationContent): boolean =>
  isRecipientValid(channel, recipient) &&
  (channel !== "email" || subject.trim() !== "") &&
  body.trim() !== "";

/** La conversation avec l'employeur ; sans numéro, WhatsApp demande à qui l'envoyer. */
export const whatsAppUrl = (phone: string, body: string): string =>
  `https://wa.me/${internationalPhone(phone, "").replace("+", "")}?text=${encodeURIComponent(body)}`;

/**
 * UC-090 R3 : le message prêt dans la messagerie du candidat. `app` ouvre son
 * application d'e-mail ; `gmail`, Gmail dans le navigateur, pour un ordinateur
 * qui n'en a pas. Aucune des deux ne sait joindre un fichier.
 */
export const mailUrls = ({
  recipient,
  subject,
  body,
}: ApplicationMessage): { app: string; gmail: string } => {
  const to = encodeURIComponent(recipient.trim());
  const title = encodeURIComponent(subject.trim().replace(/\s+/g, " "));
  // Une adresse `mailto:` attend des fins de ligne « CR LF » (RFC 6068).
  const text = encodeURIComponent(body.trim().replace(/\r?\n/g, "\r\n"));
  return {
    app: `mailto:${to.replace("%40", "@")}?subject=${title}&body=${text}`,
    gmail: `https://mail.google.com/mail/?view=cm&fs=1&to=${to}&su=${title}&body=${text}`,
  };
};

/** La page de l'annonce, si c'est bien une page web. */
export const offerPage = (url: string): string | null =>
  LINK.test(url.trim()) ? url.trim() : null;
