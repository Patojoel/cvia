import type { components } from "@/shared/api/openapi";

import type { Country } from "../../../models/Country";
import type { OtpChannel } from "../../../models/OtpChannel";
import { nationalDigits } from "../../../models/phoneNumber";
import type { SessionUser } from "../../../models/SessionUser";
import type { UiLanguage } from "../../../models/UiLanguage";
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

/** Valeurs de l'écran du numéro (E02). */
export interface PhoneFormValues {
  countryCode: string;
  nationalNumber: string;
  channel: OtpChannel;
}

type Schemas = components["schemas"];

/** Formes JSON de l'API : alias des types générés (`npm run api:types`). */
export type CountryApiDto = Schemas["CountryReadModel"];
export type MeApiDto = Schemas["MeReadModel"];
export type RequestOtpApiRequest = Schemas["RequestOtpCodeRequest"];
export type RequestOtpApiDto = Schemas["RequestOtpCodeBody"];
export type VerifyOtpApiRequest = Schemas["SignInWithOtpRequest"];
export type VerifyOtpApiDto = Schemas["SignInWithOtpBody"];
export type ChangeUiLanguageApiRequest = Schemas["ChangeUiLanguageRequest"];
export type RequestEmailConfirmationApiRequest =
  Schemas["RequestEmailConfirmationRequest"];
export type ConfirmEmailApiRequest = Schemas["ConfirmEmailRequest"];
export type RequestPhoneNumberCodeApiRequest =
  Schemas["RequestPhoneNumberCodeRequest"];
export type AddPhoneNumberApiRequest = Schemas["AddPhoneNumberRequest"];
export type RequestAccountDeletionCodeApiRequest =
  Schemas["RequestAccountDeletionCodeRequest"];
export type DeleteAccountApiRequest = Schemas["DeleteAccountRequest"];
export type DeleteAccountApiDto = Schemas["AccountDeletionBody"];
export type ChangeCountryApiRequest = Schemas["ChangeCountryRequest"];

const isOtpChannel = (value: unknown): value is OtpChannel =>
  value === "sms" || value === "whatsapp";

const asUiLanguage = (value: unknown): UiLanguage =>
  value === "en" ? "en" : "fr";

/** Seul endroit des conversions du module (CLAUDE.md, `<Module>Factory`). */
export const AuthFactory = {
  toRequestOtpCommand(
    values: PhoneFormValues,
    uiLanguage: UiLanguage,
    termsVersion: string,
  ): RequestOtpCommand {
    return {
      countryCode: values.countryCode,
      nationalNumber: nationalDigits(values.nationalNumber),
      channel: values.channel,
      uiLanguage,
      termsVersion,
    };
  },

  toRequestAccountDeletionCodeApi(
    command: RequestAccountDeletionCodeCommand,
  ): RequestAccountDeletionCodeApiRequest {
    return { channel: command.channel };
  },

  toDeleteAccountApi(command: DeleteAccountCommand): DeleteAccountApiRequest {
    return { code: command.code };
  },

  fromDeleteAccountApi(dto: DeleteAccountApiDto): DeleteAccountResponse {
    return { purgeAfter: new Date(dto.purgeAfter) };
  },

  toChangeCountryApi(command: ChangeCountryCommand): ChangeCountryApiRequest {
    return { countryCode: command.countryCode };
  },

  toChangeUiLanguageApi(
    command: ChangeUiLanguageCommand,
  ): ChangeUiLanguageApiRequest {
    return { uiLanguage: command.uiLanguage };
  },

  toRequestEmailConfirmationApi(
    command: RequestEmailConfirmationCommand,
  ): RequestEmailConfirmationApiRequest {
    return { email: command.email };
  },

  toConfirmEmailApi(command: ConfirmEmailCommand): ConfirmEmailApiRequest {
    return { token: command.token };
  },

  toRequestPhoneNumberCodeApi(
    command: RequestPhoneNumberCodeCommand,
  ): RequestPhoneNumberCodeApiRequest {
    return { ...command };
  },

  toAddPhoneNumberApi(
    command: AddPhoneNumberCommand,
  ): AddPhoneNumberApiRequest {
    return { ...command };
  },

  toRequestOtpApi(command: RequestOtpCommand): RequestOtpApiRequest {
    return { ...command };
  },

  fromRequestOtpApi(
    dto: RequestOtpApiDto,
    requested: OtpChannel,
  ): RequestOtpResponse {
    return {
      channel: isOtpChannel(dto.channel) ? dto.channel : requested,
      expiresInSeconds: dto.expiresInSeconds,
      resendAfterSeconds: dto.resendAfterSeconds,
    };
  },

  toVerifyOtpApi(command: VerifyOtpCommand): VerifyOtpApiRequest {
    return { ...command };
  },

  fromVerifyOtpApi(dto: VerifyOtpApiDto): VerifyOtpResponse {
    return {
      userId: dto.userId,
      uiLanguage: asUiLanguage(dto.uiLanguage),
      accessTokenExpiresAt: dto.accessTokenExpiresAt,
    };
  },

  fromCountryApi(dto: CountryApiDto): Country {
    return {
      code: dto.code,
      dialCode: dto.dialCode,
      nationalNumberLength: dto.nationalNumberLength,
      otpChannels: dto.otpChannels.filter(isOtpChannel),
      defaultLanguage: asUiLanguage(dto.defaultLanguage),
    };
  },

  fromMeApi(dto: MeApiDto): SessionUser {
    return {
      id: dto.id,
      countryCode: dto.countryCode,
      uiLanguage: asUiLanguage(dto.uiLanguage),
      phoneNumber: dto.phoneNumber,
      email: dto.email,
      emailVerified: dto.emailVerified,
      hasGoogleSignIn: dto.hasGoogleSignIn,
      isAdmin: dto.isAdmin,
    };
  },
};
