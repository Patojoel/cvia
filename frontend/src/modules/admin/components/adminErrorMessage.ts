import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { AdminMessage } from "@/lib/i18n/lang/admin/admin-fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Refus métier que l'admin doit comprendre : pourquoi, et quoi faire. */
export const ADMIN_ERROR_CODES = [
  "CONCURRENCY_CONFLICT",
  "PHONE_NUMBER_INVALID",
  "ACCOUNT_NOT_FOUND",
  "ACCOUNT_DELETION_PENDING",
  "INSUFFICIENT_CREDITS",
  "CREDIT_ADJUSTMENT_OUT_OF_RANGE",
  "CREDIT_ADJUSTMENT_OWN_ACCOUNT",
  "CREDIT_ADJUSTMENT_COMMENT_PERSONAL_DATA",
  "CREDIT_ADJUSTMENT_DAILY_LIMIT",
  "CREDIT_ADJUSTMENT_SOURCE_INVALID",
  "IDEMPOTENCY_KEY_REUSED",
  "ALREADY_EXISTS",
  "CREDIT_PACK_NOT_FOUND",
  "CREDIT_PACK_CREDITS_OUT_OF_RANGE",
  "CREDIT_PACK_PRICE_INVALID",
  "PAYMENT_METHOD_NOT_FOUND",
  "PAYMENT_METHOD_NOT_ACTIVATED",
  "WELCOME_BONUS_OUT_OF_RANGE",
  "USD_RATE_OUT_OF_RANGE",
  "PROMPT_NOT_FOUND",
  "PROMPT_VERSION_UNKNOWN",
  "JOB_SOURCE_LIST_WRONG_COUNTRY",
  "JOB_SOURCE_LIST_INVALID",
  "JOB_SOURCE_LIST_TOO_LARGE",
  "JOB_SITE_READING_OFF",
  "JOB_SOURCE_ACCESS_INVALID",
  "JOB_SOURCE_COUNTRY_UNKNOWN",
  "JOB_SOURCE_LINK_INVALID",
  "JOB_SOURCE_NOT_FOUND",
  "JOB_SOURCE_NOT_READY",
  "JOB_SOURCE_READING_REFUSED",
  "JOB_SOURCE_REASON_REQUIRED",
  "JOB_SOURCE_STEP_REFUSED",
  "JOB_SOURCE_TERMS_INVALID",
  "JOB_SOURCE_TRIAL_RUNNING",
] as const;

const isKnown = (code: string): code is (typeof ADMIN_ERROR_CODES)[number] =>
  (ADMIN_ERROR_CODES as readonly string[]).includes(code);

export function adminErrorMessage(
  error: ErrorState,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  if (error.code && isKnown(error.code)) {
    const id: AdminMessage = `admin.errors.${error.code}`;
    return formatMessage({ id });
  }
  return formatMessage({ id: `errors.${error.kind}` });
}
