import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Codes métier que le partage sait expliquer (`sharing.errors.<CODE>`). */
const KNOWN_CODES = new Set([
  "PUBLIC_LINK_NOT_FOUND",
  "PORTFOLIO_NOT_FOUND",
  "GLOBAL_CV_NOT_FOUND",
  "TAILORED_CV_NOT_FOUND",
  "TAILORED_CV_NOT_READY",
  "TOO_MANY_REQUESTS",
]);

export function sharingErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `sharing.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
