import type { ErrorState } from "@/shared/errors/getErrorState";

import type { ApplicationChannel } from "./Application";

export const SUBJECT_MAX = 150;
export const BODY_MAX = 4000;

/** Le message proposé, à relire, et ce que l'annonce dit pour joindre l'employeur. */
export interface ApplicationDraft {
  channel: ApplicationChannel;
  recipientEmail: string;
  recipientPhone: string;
  offerUrl: string;
  subject: string;
  emailBody: string;
  whatsAppBody: string;
  cvLanguage: "fr" | "en";
  hasLetter: boolean;
  /** L'adresse vérifiée du candidat ; `null` : pas d'e-mail possible (UC-090 R6). */
  replyTo: string | null;
}

/** Ce que le candidat écrit pour une manière d'envoyer. */
export interface ApplicationMessage {
  recipient: string;
  subject: string;
  body: string;
}

export type ApplicationMessages = Record<
  ApplicationChannel,
  ApplicationMessage
>;

/** Un envoi prêt : la manière, le destinataire et le texte. */
export interface ApplicationContent extends ApplicationMessage {
  channel: ApplicationChannel;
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

/** UC-090 R5 : un seul destinataire ; il peut manquer par WhatsApp et sur leur site. */
export const isRecipientValid = (
  channel: ApplicationChannel,
  recipient: string,
): boolean => {
  const value = recipient.trim();
  switch (channel) {
    case "email":
      return value.length <= 254 && EMAIL.test(value);
    case "whatsapp":
      return value === "" || PHONE.test(internationalPhone(value, ""));
    case "site":
      return value === "" || LINK.test(value);
  }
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
 * Après un e-mail refusé, le prochain essai est un nouvel envoi. Après une
 * coupure de réseau, il garde le même id : s'il était parti, il ne part pas
 * deux fois.
 */
export const needsNewSend = (error: Pick<ErrorState, "code">): boolean =>
  error.code === "APPLICATION_NOT_SENT" ||
  error.code === "APPLICATION_SEND_UNCERTAIN";
