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

/** Les refus de la recherche d'offres ont déjà leurs mots. */
const SEARCH_CODES = new Set([
  "JOB_SEARCH_INVALID",
  "JOB_SEARCH_NOTHING_NEW",
  "JOB_SEARCH_DAILY_LIMIT",
  "JOB_SEARCH_MONTHLY_LIMIT",
  "JOB_SEARCH_BUSY",
  "INSUFFICIENT_CREDITS",
]);

export function alertsErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  if (error.code && SEARCH_CODES.has(error.code))
    return formatMessage({
      id: `jobSearches.errors.${error.code}` as LocalMessage,
    });
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `alerts.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
