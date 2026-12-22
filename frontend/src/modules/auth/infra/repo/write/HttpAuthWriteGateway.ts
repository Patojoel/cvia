import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AuthWriteGateway } from "../../../gateway/write/AuthWriteGateway";
import type { AddPhoneNumberCommand } from "../../../usecases/add-phone-number/AddPhoneNumberCommand";
import type { ChangeCountryCommand } from "../../../usecases/change-country/ChangeCountryCommand";
import type { ChangeUiLanguageCommand } from "../../../usecases/change-ui-language/ChangeUiLanguageCommand";
import type { ConfirmEmailCommand } from "../../../usecases/confirm-email/ConfirmEmailCommand";
import type { DeleteAccountCommand } from "../../../usecases/delete-account/DeleteAccountCommand";
import type { DeleteAccountResponse } from "../../../usecases/delete-account/DeleteAccountResponse";
import type { RequestAccountDeletionCodeCommand } from "../../../usecases/request-account-deletion-code/RequestAccountDeletionCodeCommand";
import type { RequestEmailConfirmationCommand } from "../../../usecases/request-email-confirmation/RequestEmailConfirmationCommand";
import type { RequestOtpCommand } from "../../../usecases/request-otp/RequestOtpCommand";
import type { RequestOtpResponse } from "../../../usecases/request-otp/RequestOtpResponse";
import type { RequestPhoneNumberCodeCommand } from "../../../usecases/request-phone-number-code/RequestPhoneNumberCodeCommand";
import type { VerifyOtpCommand } from "../../../usecases/verify-otp/VerifyOtpCommand";
import type { VerifyOtpResponse } from "../../../usecases/verify-otp/VerifyOtpResponse";
import { authApiRoutes } from "../api-routes/auth-api-routes";
import {
  AuthFactory,
  type DeleteAccountApiDto,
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

  /** UC-008 : 204 ; l'adresse est gardée non vérifiée et reçoit un lien. */
  requestEmailConfirmation(
    command: RequestEmailConfirmationCommand,
  ): Promise<void> {
    return this.putWithResult<void>({
      url: authApiRoutes.email,
      command: AuthFactory.toRequestEmailConfirmationApi(command),
    });
  }

  /** UC-012 : même réponse que la demande de code de connexion ; le cookie d'appareil est posé par l'API. */
  async requestPhoneNumberCode(
    command: RequestPhoneNumberCodeCommand,
  ): Promise<RequestOtpResponse> {
    const body = await this.postWithResult<RequestOtpApiDto>({
      url: authApiRoutes.phoneNumberCode,
      command: AuthFactory.toRequestPhoneNumberCodeApi(command),
    });
    return AuthFactory.fromRequestOtpApi(body, command.channel);
  }

  /** UC-012 : 204, y compris pour un rejeu. */
  addPhoneNumber(command: AddPhoneNumberCommand): Promise<void> {
    return this.putWithResult<void>({
      url: authApiRoutes.phoneNumber,
      command: AuthFactory.toAddPhoneNumberApi(command),
    });
  }

  /** UC-010 : même réponse que la demande de code de connexion ; le code part sur le numéro du compte. */
  async requestAccountDeletionCode(
    command: RequestAccountDeletionCodeCommand,
  ): Promise<RequestOtpResponse> {
    const body = await this.postWithResult<RequestOtpApiDto>({
      url: authApiRoutes.accountDeletionCode,
      command: AuthFactory.toRequestAccountDeletionCodeApi(command),
    });
    return AuthFactory.fromRequestOtpApi(body, command.channel);
  }

  /** UC-010 : l'API efface aussi les cookies de session. */
  async deleteAccount(
    command: DeleteAccountCommand,
  ): Promise<DeleteAccountResponse> {
    const body = await this.postWithResult<DeleteAccountApiDto>({
      url: authApiRoutes.accountDeletion,
      command: AuthFactory.toDeleteAccountApi(command),
    });
    return AuthFactory.fromDeleteAccountApi(body);
  }

  /** UC-007b : 204 sans corps, y compris pour le pays déjà actif. */
  changeCountry(command: ChangeCountryCommand): Promise<void> {
    return this.putWithResult<void>({
      url: authApiRoutes.country,
      command: AuthFactory.toChangeCountryApi(command),
    });
  }

  /** UC-009 : route anonyme, 204. */
  confirmEmail(command: ConfirmEmailCommand): Promise<void> {
    return this.postWithResult<void>({
      url: authApiRoutes.confirmEmail,
      command: AuthFactory.toConfirmEmailApi(command),
    });
  }

  /** UC-007a : 204 sans corps, même si la langue est déjà active. */
  changeUiLanguage(command: ChangeUiLanguageCommand): Promise<void> {
    return this.putWithResult<void>({
      url: authApiRoutes.uiLanguage,
      command: AuthFactory.toChangeUiLanguageApi(command),
    });
  }
}
