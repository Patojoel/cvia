import type { creditsFrLang } from "./credits-fr";

export const creditsEnLang: Record<keyof typeof creditsFrLang, string> = {
  "credits.topUp": "Top up my credits",
  "credits.topUpShort": "Top up",
  "credits.topUpHint": "By Mobile Money",
  "credits.payWith": "You pay with",
  "credits.price.offered":
    "{count, plural, one {# free credit} other {# free credits}}",
  "credits.price.mixed":
    "{count, plural, one {# credit} other {# credits}} ({offered} free)",
  "credits.price.bought": "{count, plural, one {# credit} other {# credits}}",
  "credits.waiting.title":
    "{count, plural, one {# free credit is} other {# free credits are}} waiting for you",
  "credits.waiting.body":
    "Verify your phone number to receive {count, plural, one {it} other {them}}. Valid once per phone number.",
  "credits.waiting.once": "Valid once per phone number.",
  "credits.waiting.missing":
    "No credits added: this number has probably already received its free credits. Creating your CV is still free.",
  "credits.waiting.action": "Verify my number",
  "credits.waiting.receive":
    "{count, plural, one {Get my free credit} other {Get my # free credits}}",
  "credits.offered.title":
    "{count, plural, one {# free credit} other {# free credits}} to get started",
  "credits.offered.body":
    "{count, plural, one {It pays} other {They pay}} for your first actions with AI, until {date}.",
  "credits.offered.left":
    "{count, plural, one {You have # free credit left.} other {You have # free credits left.}}",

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
  "credits.errors.PAYER_NUMBER_LIMIT_REACHED":
    "This number already got 5 payment requests in an hour. Wait a little, or pay with another number.",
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
