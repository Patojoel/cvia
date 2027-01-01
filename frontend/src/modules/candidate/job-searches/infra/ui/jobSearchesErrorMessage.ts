import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Codes métier que ces écrans savent expliquer (`jobSearches.errors.<CODE>`). */
const KNOWN_CODES = new Set([
  "AI_TOO_MANY_REJECTIONS",
  "JOB_SEARCH_INVALID",
  "JOB_SEARCH_DAILY_LIMIT",
  "JOB_SEARCH_MONTHLY_LIMIT",
  "JOB_SEARCH_EMPTY_LIMIT",
  "JOB_SEARCH_ELSEWHERE_CLOSED",
  "JOB_SEARCH_ELSEWHERE_DONE",
  "JOB_SEARCH_NOTHING_NEW",
  "JOB_SEARCH_BUSY",
  "JOB_SEARCH_RANKING_DONE",
  "JOB_SEARCH_RANKING_LIMIT",
  "JOB_SEARCH_UNAVAILABLE",
  "JOB_SEARCH_NOT_FOUND",
  "INSUFFICIENT_CREDITS",
  "GLOBAL_CV_NOT_FOUND",
  "TAILORED_CV_NOT_FOUND",
  "JOB_OFFER_DAILY_LIMIT",
  "TOO_MANY_REQUESTS",
]);

export function jobSearchesErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `jobSearches.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
