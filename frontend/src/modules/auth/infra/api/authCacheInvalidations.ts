import { invalidateWhen } from "@/app/store/invalidate-when";

import { addPhoneNumberAsync } from "../../usecases/add-phone-number/AddPhoneNumberAsync";
import { sendPendingUiLanguage } from "../../usecases/change-ui-language/ChangeUiLanguageAsync";
import { changeCountryAsync } from "../../usecases/change-country/ChangeCountryAsync";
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
  // UC-007b R5 : packs, prix et moyens de paiement suivent le nouveau pays.
  invalidateWhen(changeCountryAsync, [
    ...ME,
    { type: "CreditPacks" as const, id: "MINE" },
    { type: "PaymentMethods" as const, id: "MINE" },
  ]),
  // Seulement si une langue est vraiment partie (UC-007a). Les noms des packs
  // arrivent dans la langue du compte : ils se relisent aussi.
  invalidateWhen(
    sendPendingUiLanguage,
    [...ME, { type: "CreditPacks" as const, id: "MINE" }],
    (sent) => sent,
  ),
];
