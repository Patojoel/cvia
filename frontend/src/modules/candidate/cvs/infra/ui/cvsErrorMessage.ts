import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Codes métier que les écrans CV savent expliquer (`cvs.errors.<CODE>`). */
const KNOWN_CODES = new Set([
  "AI_TOO_MANY_REJECTIONS",
  "GLOBAL_CV_EXISTS",
  "GLOBAL_CV_NOT_FOUND",
  "CV_DOCUMENT_INVALID",
  "CV_DRAFT_INCOMPLETE",
  "CV_FILE_NOT_SUPPORTED",
  "CV_IMPORT_NOT_FOUND",
  "AUDIO_NOT_SUPPORTED",
  "INSUFFICIENT_CREDITS",
  "AI_UNAVAILABLE",
  "AI_OUTPUT_REJECTED",
  "AI_FAILED",
  "PHOTO_CHANGED",
  "AI_JOB_UNREADABLE",
  "AI_JOB_NOT_FOUND",
  "CONCURRENCY_CONFLICT",
  "IDEMPOTENCY_KEY_REUSED",
  "TOO_MANY_REQUESTS",
  "CV_SECTION_NOT_IMPROVABLE",
  "CV_SECTION_EMPTY",
  "CV_IMPROVEMENT_NOT_FOUND",
  "TAILORED_CV_NOT_FOUND",
  "TAILORED_CV_COPIES_LIMIT",
  "TAILORED_CV_NOT_READY",
  "TAILORED_CV_TITLE_INVALID",
  "TAILORED_CV_LANGUAGE_INVALID",
  "JOB_OFFER_NOT_READY",
  "JOB_OFFER_NOT_FOUND",
  "COVER_LETTER_NOT_FOUND",
  "COVER_LETTER_NOT_READY",
  "COVER_LETTER_TONE_INVALID",
  "COVER_LETTER_BODY_INVALID",
  "VERSION_NOT_FOUND",
  "CV_ALREADY_IN_LANGUAGE",
  "TAILORED_CV_WITHOUT_OFFER",
  "TAILORING_UNCHANGED",
  "OFFER_ANSWERS_INVALID",
  "OFFER_COMPARISON_NOT_READY",
  "OFFER_COMPARISON_OUTDATED",
  "OFFER_COMPARISON_DAILY_LIMIT",
]);

/** Message d'un refus (ou d'une tâche échouée) : pourquoi, et quoi faire ensuite. */
export function cvsErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `cvs.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}

/** Le message d'une tâche échouée, à partir de son code. */
export const failedJobMessage = (
  errorCode: string | null,
  formatMessage: I18nBehavior["formatMessage"],
): string =>
  cvsErrorMessage(
    { kind: "server", code: errorCode ?? "AI_FAILED" },
    formatMessage,
  );
