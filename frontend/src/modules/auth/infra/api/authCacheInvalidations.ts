import { invalidateWhen } from "@/app/store/invalidate-when";

import { addPhoneNumberAsync } from "../../usecases/add-phone-number/AddPhoneNumberAsync";
import { sendPendingUiLanguage } from "../../usecases/change-ui-language/ChangeUiLanguageAsync";
import { confirmEmailAsync } from "../../usecases/confirm-email/ConfirmEmailAsync";
import { requestEmailConfirmationAsync } from "../../usecases/request-email-confirmation/RequestEmailConfirmationAsync";
import { verifyOtpAsync } from "../../usecases/verify-otp/VerifyOtpAsync";

const ME = [{ type: "Session" as const, id: "ME" }];

/** Les écritures qui changent le compte connecté le font relire (`GET /me`). */
export const authCacheInvalidations = [
  invalidateWhen(verifyOtpAsync, ME),
  invalidateWhen(addPhoneNumberAsync, ME),
  invalidateWhen(requestEmailConfirmationAsync, ME),
  invalidateWhen(confirmEmailAsync, ME),
  // Seulement si une langue est vraiment partie (UC-007a).
  invalidateWhen(sendPendingUiLanguage, ME, (sent) => sent),
];
