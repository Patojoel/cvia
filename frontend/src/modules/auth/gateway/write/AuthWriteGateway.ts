import type { AddPhoneNumberCommand } from "../../usecases/add-phone-number/AddPhoneNumberCommand";
import type { ChangeCountryCommand } from "../../usecases/change-country/ChangeCountryCommand";
import type { ChangeUiLanguageCommand } from "../../usecases/change-ui-language/ChangeUiLanguageCommand";
import type { ConfirmEmailCommand } from "../../usecases/confirm-email/ConfirmEmailCommand";
import type { DeleteAccountCommand } from "../../usecases/delete-account/DeleteAccountCommand";
import type { DeleteAccountResponse } from "../../usecases/delete-account/DeleteAccountResponse";
import type { RequestAccountDeletionCodeCommand } from "../../usecases/request-account-deletion-code/RequestAccountDeletionCodeCommand";
import type { RequestEmailConfirmationCommand } from "../../usecases/request-email-confirmation/RequestEmailConfirmationCommand";
import type { RequestOtpCommand } from "../../usecases/request-otp/RequestOtpCommand";
import type { RequestOtpResponse } from "../../usecases/request-otp/RequestOtpResponse";
import type { RequestPhoneNumberCodeCommand } from "../../usecases/request-phone-number-code/RequestPhoneNumberCodeCommand";
import type { VerifyOtpCommand } from "../../usecases/verify-otp/VerifyOtpCommand";
import type { VerifyOtpResponse } from "../../usecases/verify-otp/VerifyOtpResponse";

/** Port d'écriture : `HttpAuthWriteGateway`, ou un fake en test. */
export interface AuthWriteGateway {
  requestOtp(command: RequestOtpCommand): Promise<RequestOtpResponse>;
  verifyOtp(command: VerifyOtpCommand): Promise<VerifyOtpResponse>;
  logOut(): Promise<void>;
  changeUiLanguage(command: ChangeUiLanguageCommand): Promise<void>;
  requestEmailConfirmation(
    command: RequestEmailConfirmationCommand,
  ): Promise<void>;
  confirmEmail(command: ConfirmEmailCommand): Promise<void>;
  requestPhoneNumberCode(
    command: RequestPhoneNumberCodeCommand,
  ): Promise<RequestOtpResponse>;
  addPhoneNumber(command: AddPhoneNumberCommand): Promise<void>;
  requestAccountDeletionCode(
    command: RequestAccountDeletionCodeCommand,
  ): Promise<RequestOtpResponse>;
  deleteAccount(command: DeleteAccountCommand): Promise<DeleteAccountResponse>;
  changeCountry(command: ChangeCountryCommand): Promise<void>;
}
