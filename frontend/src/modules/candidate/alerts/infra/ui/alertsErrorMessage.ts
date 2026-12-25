import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

const KNOWN_CODES = new Set([
  "JOB_ALERT_LIMIT",
  "JOB_ALERT_INVALID",
  "JOB_ALERT_NOT_FOUND",
  "GLOBAL_CV_NOT_FOUND",
  "PUSH_SUBSCRIPTION_INVALID",
  "JOB_OFFER_DAILY_LIMIT",
  "TOO_MANY_REQUESTS",
]);

/** Le refus de la recherche d'offres a déjà ses mots. */
export function alertsErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  if (error.code === "JOB_SEARCH_INVALID")
    return formatMessage({ id: "jobSearches.errors.JOB_SEARCH_INVALID" });
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `alerts.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
