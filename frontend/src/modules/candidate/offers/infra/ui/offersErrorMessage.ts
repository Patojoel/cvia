import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Codes métier que les écrans des offres savent expliquer (`offers.errors.<CODE>`). */
const KNOWN_CODES = new Set([
  "AI_TOO_MANY_REJECTIONS",
  "JOB_OFFER_NOT_FOUND",
  "JOB_OFFER_TEXT_TOO_SHORT",
  "JOB_OFFER_TEXT_TOO_LONG",
  "JOB_OFFER_IMAGE_NOT_SUPPORTED",
  "JOB_OFFER_DAILY_LIMIT",
  "NOT_A_JOB_OFFER",
  "JOB_OFFER_SHEET_INVALID",
  "JOB_OFFER_NOT_READY",
  "JOB_OFFER_LINK_INVALID",
  "JOB_OFFER_LINK_UNREADABLE",
  "CONCURRENCY_CONFLICT",
  "AI_UNAVAILABLE",
  "AI_OUTPUT_REJECTED",
  "AI_FAILED",
  "TOO_MANY_REQUESTS",
]);

/** Message d'un refus ou d'une lecture échouée : pourquoi, et quoi faire ensuite. */
export function offersErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `offers.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
