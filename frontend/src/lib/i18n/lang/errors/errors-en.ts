import type { errorsFrLang } from "./errors-fr";

export const errorsEnLang: Record<keyof typeof errorsFrLang, string> = {
  "errors.network":
    "Cannot reach the server. Check your internet connection, then try again.",
  "errors.unauthorized": "Your session has expired. Sign in again to continue.",
  "errors.forbidden": "You do not have access to this page.",
  "errors.notFound": "This item no longer exists or has been deleted.",
  "errors.conflict":
    "This item changed in the meantime. Reload the page, then try again.",
  "errors.validation":
    "Some information is invalid. Fix the highlighted fields.",
  "errors.business": "This action is not possible right now.",
  "errors.rateLimited": "Too many attempts. Wait a minute, then try again.",
  "errors.server": "The service is having trouble. Try again in a few minutes.",
  "errors.unknown": "An unexpected error occurred. Try again.",
};
