import type { Country } from "../../../models/Country";
import type { OtpChannel } from "../../../models/OtpChannel";
import { nationalDigits } from "../../../models/phoneNumber";
import type { SessionUser } from "../../../models/SessionUser";
import type { UiLanguage } from "../../../models/UiLanguage";
import type { RequestOtpCommand } from "../../../usecases/request-otp/RequestOtpCommand";

/** Valeurs de l'écran du numéro (E02). */
export interface PhoneFormValues {
  countryCode: string;
  nationalNumber: string;
  channel: OtpChannel;
}

/** Formes JSON de l'API (remplacées par les types générés de `openapi.d.ts`). */
export interface CountryApiDto {
  code: string;
  dialCode: string;
  nationalNumberLength: number;
  otpChannels: readonly string[];
  defaultLanguage: string;
}

export interface MeApiDto {
  id: string;
  countryCode: string;
  uiLanguage: string;
  phoneNumber?: string | null;
  email?: string | null;
  hasGoogleSignIn: boolean;
}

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
      phoneNumber: dto.phoneNumber ?? null,
      email: dto.email ?? null,
      hasGoogleSignIn: dto.hasGoogleSignIn,
    };
  },
};
