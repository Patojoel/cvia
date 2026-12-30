import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Codes métier de l'API que les écrans de recharge savent expliquer (`credits.errors.<CODE>`). */
const KNOWN_CODES = new Set([
  "PHONE_NUMBER_REQUIRED",
  "CREDIT_PACK_NOT_FOUND",
  "CREDIT_PACK_UNAVAILABLE",
  "CREDIT_PACK_CHANGED",
  "PAYMENT_METHOD_UNAVAILABLE",
  "PAYER_NUMBER_INVALID",
  "PAYER_NUMBER_LIMIT_REACHED",
  "PAYMENT_ALREADY_PENDING",
  "IDEMPOTENCY_KEY_REUSED",
  "PAYMENT_UNAVAILABLE",
  "PAYMENT_NOT_FOUND",
  "TOO_MANY_REQUESTS",
]);

/**
 * Message d'un refus : pourquoi, et quoi faire ensuite. Jamais le texte brut
 * de l'API ; un code inconnu retombe sur le message de sa nature.
 */
export function creditsErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `credits.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
