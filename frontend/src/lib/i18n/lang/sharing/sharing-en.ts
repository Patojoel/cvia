import type { sharingFrLang } from "./sharing-fr";

export const sharingEnLang: Record<keyof typeof sharingFrLang, string> = {
  "sharing.action": "Share with a link",
  "sharing.title": "Share with a link",
  "sharing.private":
    "Never shown: date of birth, nationality, marital status and referees.",
  "sharing.showPhone": "Show my phone number",
  "sharing.create": "Create link",
  "sharing.open": "Link open: anyone who has it can see the page.",
  "sharing.copy": "Copy link",
  "sharing.copied": "Link copied.",
  "sharing.copyFailed": "Copy failed. Press and hold the address to copy it.",
  "sharing.share": "Share",
  "sharing.whatsapp": "Send by WhatsApp",
  "sharing.view": "View page",
  "sharing.qr.label": "QR code of the address",
  "sharing.qr.large": "Show large",
  "sharing.qr.small": "Make smaller",
  "sharing.qr.download": "Download QR code",
  "sharing.qr.failed":
    "The QR code could not be drawn. The address still works.",
  "sharing.close": "Close link",
  "sharing.close.text":
    "The page will stop working and this address will never be used again, even if you open a new link.",
  "sharing.close.confirm": "Yes, close the link",
  "sharing.close.keep": "Keep the link",
  "sharing.message.cv": "Here is my CV:",
  "sharing.message.portfolio": "Here is my portfolio:",
  "sharing.errors.PUBLIC_LINK_NOT_FOUND": "This link is already closed.",
  "sharing.errors.PORTFOLIO_NOT_FOUND":
    "Add a project to your portfolio first.",
  "sharing.errors.GLOBAL_CV_NOT_FOUND": "Create your main CV first.",
  "sharing.errors.TAILORED_CV_NOT_FOUND": "This CV no longer exists.",
  "sharing.errors.TAILORED_CV_NOT_READY":
    "This CV is not ready yet. Try again once it is written.",
  "sharing.errors.TOO_MANY_REQUESTS":
    "Too many requests. Try again in an hour.",
};
