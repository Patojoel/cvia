import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import type { ErrorState } from "@/shared/errors/getErrorState";

/** Codes métier que les écrans des candidatures savent expliquer (`applications.errors.<CODE>`). */
const KNOWN_CODES = new Set([
  "APPLICATION_NOT_FOUND",
  "APPLICATION_ALREADY_EXISTS",
  "APPLICATION_EMAIL_NOT_VERIFIED",
  "APPLICATION_RECIPIENT_INVALID",
  "APPLICATION_MESSAGE_INVALID",
  "APPLICATION_DAILY_LIMIT",
  "APPLICATION_NOT_SENT",
  "APPLICATION_SEND_UNCERTAIN",
  "APPLICATION_CLOSED",
  "FOLLOW_UP_TOO_SOON",
  "FOLLOW_UP_LIMIT",
  "APPLICATION_STEP_INVALID",
  "APPLICATION_NOTE_TOO_LONG",
  "TAILORED_CV_NOT_FOUND",
  "GLOBAL_CV_NOT_FOUND",
  "CONCURRENCY_CONFLICT",
  "TOO_MANY_REQUESTS",
]);

/** Message d'un refus : pourquoi, et quoi faire ensuite. */
export function applicationsErrorMessage(
  error: Pick<ErrorState, "kind" | "code">,
  formatMessage: I18nBehavior["formatMessage"],
): string {
  return error.code && KNOWN_CODES.has(error.code)
    ? formatMessage({ id: `applications.errors.${error.code}` as LocalMessage })
    : formatMessage({ id: `errors.${error.kind}` as LocalMessage });
}
