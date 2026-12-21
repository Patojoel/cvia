import type { ChangeUiLanguageCommand } from "../../usecases/change-ui-language/ChangeUiLanguageCommand";
import type { ConfirmEmailCommand } from "../../usecases/confirm-email/ConfirmEmailCommand";
import type { RequestEmailConfirmationCommand } from "../../usecases/request-email-confirmation/RequestEmailConfirmationCommand";
import type { RequestOtpCommand } from "../../usecases/request-otp/RequestOtpCommand";
import type { RequestOtpResponse } from "../../usecases/request-otp/RequestOtpResponse";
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
}
