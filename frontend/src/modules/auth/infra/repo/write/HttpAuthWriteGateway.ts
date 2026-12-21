import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AuthWriteGateway } from "../../../gateway/write/AuthWriteGateway";
import type { RequestOtpCommand } from "../../../usecases/request-otp/RequestOtpCommand";
import type { RequestOtpResponse } from "../../../usecases/request-otp/RequestOtpResponse";
import type { VerifyOtpCommand } from "../../../usecases/verify-otp/VerifyOtpCommand";
import type { VerifyOtpResponse } from "../../../usecases/verify-otp/VerifyOtpResponse";
import { authApiRoutes } from "../api-routes/auth-api-routes";

export class HttpAuthWriteGateway
  extends HttpProvider
  implements AuthWriteGateway
{
  requestOtp(command: RequestOtpCommand): Promise<RequestOtpResponse> {
    return this.postWithResult({ url: authApiRoutes.requestOtp, command });
  }

  verifyOtp(command: VerifyOtpCommand): Promise<VerifyOtpResponse> {
    return this.postWithResult({ url: authApiRoutes.verifyOtp, command });
  }

  logOut(): Promise<void> {
    return this.deleteWithResult({ url: authApiRoutes.session });
  }
}
