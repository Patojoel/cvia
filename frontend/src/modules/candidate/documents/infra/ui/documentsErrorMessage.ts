import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Codes métier que les écrans de mise en page savent expliquer (`documents.errors.<CODE>`). */
const KNOWN_CODES = new Set([
  "AI_TOO_MANY_REJECTIONS",
  "PHOTO_NOT_SUPPORTED",
  "CV_PHOTO_NOT_FOUND",
  "PHOTO_RETOUCH_MISSING",
  "PHOTO_CHANGED",
  "CV_TEMPLATE_NOT_AVAILABLE",
  "CV_FORMAT_UNKNOWN",
  "GLOBAL_CV_NOT_FOUND",
  "INSUFFICIENT_CREDITS",
  "IDEMPOTENCY_KEY_REUSED",
  "CONCURRENCY_CONFLICT",
  "AI_UNAVAILABLE",
  "TOO_MANY_REQUESTS",
  "CV_STYLE_INVALID",
  "CV_COLOR_UNREADABLE",
]);

/** Message d'un refus : pourquoi, et quoi faire ensuite. */
export function documentsErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `documents.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
