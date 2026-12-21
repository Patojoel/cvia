import type { ChangeUiLanguageCommand } from "../../usecases/change-ui-language/ChangeUiLanguageCommand";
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
}
