import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Codes métier que les écrans du portfolio savent expliquer (`portfolio.errors.<CODE>`). */
const KNOWN_CODES = new Set([
  "PORTFOLIO_NOT_FOUND",
  "PORTFOLIO_PROJECT_NOT_FOUND",
  "PORTFOLIO_IMAGE_NOT_FOUND",
  "PORTFOLIO_TEMPLATE_UNKNOWN",
  "PORTFOLIO_PROJECT_INVALID",
  "PORTFOLIO_LINK_INVALID",
  "PORTFOLIO_PROJECT_LIMIT",
  "PORTFOLIO_ADDRESS_TAKEN",
  "PORTFOLIO_ADDRESS_INVALID",
  "PORTFOLIO_NOT_READY",
  "PORTFOLIO_IMAGE_LIMIT",
  "PORTFOLIO_IMAGE_INVALID",
  "PROJECT_DESCRIPTION_NOT_FOUND",
  "INSUFFICIENT_CREDITS",
  "AI_UNAVAILABLE",
  "AI_OUTPUT_REJECTED",
  "AI_TOO_MANY_REJECTIONS",
  "TOO_MANY_REQUESTS",
]);

export function portfolioErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `portfolio.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
