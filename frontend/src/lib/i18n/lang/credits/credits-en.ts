import type { creditsFrLang } from "./credits-fr";

export const creditsEnLang: Record<keyof typeof creditsFrLang, string> = {
  "credits.errors.PHONE_NUMBER_REQUIRED":
    "Add and verify your phone number before topping up.",
  "credits.errors.CREDIT_PACK_NOT_FOUND":
    "This pack is no longer offered in your country. Choose another one.",
  "credits.errors.CREDIT_PACK_UNAVAILABLE":
    "This pack has just been taken off sale. Choose another one.",
  "credits.errors.CREDIT_PACK_CHANGED":
    "This pack has just changed. Check its credits and price, then pay.",
  "credits.errors.PAYMENT_METHOD_UNAVAILABLE":
    "This operator is not available in your country. Choose another one.",
  "credits.errors.PAYER_NUMBER_INVALID":
    "This number has the wrong format. Check it, without the country code.",
  "credits.errors.PAYMENT_ALREADY_PENDING":
    "A payment is already waiting for your approval. Approve it on your phone, or wait 10 minutes.",
  "credits.errors.IDEMPOTENCY_KEY_REUSED":
    "This request was already used. Go back to the packs and start again.",
  "credits.errors.PAYMENT_UNAVAILABLE":
    "Payment is unavailable for a moment. Try again shortly.",
  "credits.errors.PAYMENT_NOT_FOUND":
    "This payment cannot be found. Check your balance in the Credits tab.",
  "credits.errors.TOO_MANY_REQUESTS":
    "Too many payments requested. Try again in an hour.",
};
