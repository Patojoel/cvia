import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AuthWriteGateway } from "../../../gateway/write/AuthWriteGateway";
import type { ChangeUiLanguageCommand } from "../../../usecases/change-ui-language/ChangeUiLanguageCommand";
import type { RequestOtpCommand } from "../../../usecases/request-otp/RequestOtpCommand";
import type { RequestOtpResponse } from "../../../usecases/request-otp/RequestOtpResponse";
import type { VerifyOtpCommand } from "../../../usecases/verify-otp/VerifyOtpCommand";
import type { VerifyOtpResponse } from "../../../usecases/verify-otp/VerifyOtpResponse";
import { authApiRoutes } from "../api-routes/auth-api-routes";
import {
  AuthFactory,
  type RequestOtpApiDto,
  type VerifyOtpApiDto,
} from "../factory/AuthFactory";

export class HttpAuthWriteGateway
  extends HttpProvider
  implements AuthWriteGateway
{
  async requestOtp(command: RequestOtpCommand): Promise<RequestOtpResponse> {
    const body = await this.postWithResult<RequestOtpApiDto>({
      url: authApiRoutes.requestOtp,
      command: AuthFactory.toRequestOtpApi(command),
    });
    return AuthFactory.fromRequestOtpApi(body, command.channel);
  }

  async verifyOtp(command: VerifyOtpCommand): Promise<VerifyOtpResponse> {
    const body = await this.postWithResult<VerifyOtpApiDto>({
      url: authApiRoutes.verifyOtp,
      command: AuthFactory.toVerifyOtpApi(command),
    });
    return AuthFactory.fromVerifyOtpApi(body);
  }

  logOut(): Promise<void> {
    return this.deleteWithResult({ url: authApiRoutes.session });
  }

  /** UC-007a : 204 sans corps, même si la langue est déjà active. */
  changeUiLanguage(command: ChangeUiLanguageCommand): Promise<void> {
    return this.putWithResult<void>({
      url: authApiRoutes.uiLanguage,
      command: AuthFactory.toChangeUiLanguageApi(command),
    });
  }
}
