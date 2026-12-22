import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Codes métier de l'API que l'écran sait expliquer (`auth.errors.<CODE>`). */
const KNOWN_CODES = new Set([
  "COUNTRY_NOT_AVAILABLE",
  "PHONE_NUMBER_INVALID",
  "OTP_CHANNEL_UNAVAILABLE",
  "TERMS_NOT_ACCEPTED",
  "OTP_RESEND_TOO_EARLY",
  "OTP_TOO_MANY_REQUESTS",
  "PHONE_NUMBER_LOCKED",
  "OTP_DELIVERY_FAILED",
  "OTP_INVALID",
  "OTP_EXPIRED",
  "OTP_NO_LONGER_VALID",
  "EMAIL_ALREADY_USED",
  "GOOGLE_EMAIL_NOT_VERIFIED",
  "GOOGLE_STATE_INVALID",
  "GOOGLE_UNAVAILABLE",
  "GOOGLE_CANCELLED",
  "TOO_MANY_REQUESTS",
  "SIGN_IN_CONFLICT",
  "INVALID_REQUEST",
  "EMAIL_INVALID",
  "EMAIL_ALREADY_VERIFIED",
  "EMAIL_TAKEN",
  "EMAIL_LINK_INVALID",
  "EMAIL_LINK_EXPIRED",
  "EMAIL_DELIVERY_FAILED",
  "PHONE_NUMBER_ALREADY_SET",
  "PHONE_NUMBER_TAKEN",
  "ACCOUNT_DELETED",
  "ACCOUNT_DELETION_PENDING",
  "SIGN_IN_REQUIRED",
  "DELETION_REQUIRES_GOOGLE",
  "GOOGLE_ACCOUNT_MISMATCH",
  "GOOGLE_ALREADY_LINKED",
  "GOOGLE_ACCOUNT_TAKEN",
  "COUNTRY_CHANGE_TOO_SOON",
  "PAYMENT_PENDING",
]);

export const isKnownAuthCode = (
  code: string | null | undefined,
): code is string => !!code && KNOWN_CODES.has(code);

/**
 * Message d'un refus : pourquoi, et quoi faire ensuite. Jamais le texte brut
 * de l'API ; un code inconnu retombe sur le message de sa nature.
 */
export function authErrorMessage(
  error: Pick<
    ErrorState,
    "kind" | "code" | "retryAfterSeconds" | "remainingAttempts"
  >,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  if (isKnownAuthCode(error.code)) {
    const seconds = error.retryAfterSeconds ?? 0;
    return formatMessage({
      id: `auth.errors.${error.code}` as LocalMessage,
      values: {
        seconds,
        minutes: Math.max(1, Math.ceil(seconds / 60)),
        remaining: error.remainingAttempts ?? 0,
      },
    });
  }

  return formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
