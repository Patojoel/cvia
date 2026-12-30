import type { AuthReadGateway } from "../../gateway/read/AuthReadGateway";
import type { AuthWriteGateway } from "../../gateway/write/AuthWriteGateway";
import type { Country } from "../../models/Country";
import type { SessionUser } from "../../models/SessionUser";
import type { UiLanguage } from "../../models/UiLanguage";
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

export const CAMEROON: Country = {
  code: "CM",
  dialCode: "+237",
  nationalNumberLength: 9,
  otpChannels: ["whatsapp"],
  defaultLanguage: "fr",
};

/** Fakes écrits à la main (pas de mock de module, CLAUDE.md). */
export class FakeAuthReadGateway implements AuthReadGateway {
  meCalls = 0;
  countries: Country[] = [CAMEROON];
  me: () => Promise<SessionUser> = () =>
    Promise.reject(new Error("pas de session"));

  async listCountries(): Promise<Country[]> {
    return this.countries;
  }

  async getMe(): Promise<SessionUser> {
    this.meCalls += 1;
    return this.me();
  }
}

export class FakeAuthWriteGateway implements AuthWriteGateway {
  readonly requested: RequestOtpCommand[] = [];
  readonly verified: VerifyOtpCommand[] = [];
  logOutCalls = 0;
  requestAnswer: () => Promise<RequestOtpResponse> = async () => ({
    channel: "whatsapp",
    expiresInSeconds: 300,
    resendAfterSeconds: 60,
  });
  verifyAnswer: () => Promise<VerifyOtpResponse> = async () => ({
    userId: "0193f0a0-0000-7000-8000-000000000001",
    uiLanguage: "fr",
    accessTokenExpiresAt: "2026-12-21T10:15:00Z",
  });
  logOutAnswer: () => Promise<void> = async () => undefined;
  /** Langues reçues par l'API, dans l'ordre d'envoi (UC-007a). */
  readonly uiLanguages: UiLanguage[] = [];
  uiLanguageAnswer: () => Promise<void> = async () => undefined;

  /** Adresses et jetons reçus par l'API (UC-008, UC-009). */
  readonly emails: string[] = [];
  readonly confirmedTokens: string[] = [];
  emailAnswer: () => Promise<void> = async () => undefined;
  confirmAnswer: () => Promise<void> = async () => undefined;

  async requestEmailConfirmation(
    command: RequestEmailConfirmationCommand,
  ): Promise<void> {
    this.emails.push(command.email);
    return this.emailAnswer();
  }

  /** Numéros demandés et ajoutés (UC-012). */
  readonly phoneCodeRequests: RequestPhoneNumberCodeCommand[] = [];
  readonly addedPhones: AddPhoneNumberCommand[] = [];
  addPhoneAnswer: () => Promise<void> = async () => undefined;

  async requestPhoneNumberCode(
    command: RequestPhoneNumberCodeCommand,
  ): Promise<RequestOtpResponse> {
    this.phoneCodeRequests.push(command);
    return this.requestAnswer();
  }

  async addPhoneNumber(command: AddPhoneNumberCommand): Promise<void> {
    this.addedPhones.push(command);
    return this.addPhoneAnswer();
  }

  /** Suppression (UC-010) et pays (UC-007b). */
  readonly deletionCodeRequests: RequestAccountDeletionCodeCommand[] = [];
  readonly deletions: DeleteAccountCommand[] = [];
  deleteAnswer: () => Promise<DeleteAccountResponse> = async () => ({
    purgeAfter: new Date("2027-01-20T10:00:00Z"),
  });
  readonly countries: string[] = [];
  countryAnswer: () => Promise<void> = async () => undefined;

  async requestAccountDeletionCode(
    command: RequestAccountDeletionCodeCommand,
  ): Promise<RequestOtpResponse> {
    this.deletionCodeRequests.push(command);
    return this.requestAnswer();
  }

  async deleteAccount(
    command: DeleteAccountCommand,
  ): Promise<DeleteAccountResponse> {
    this.deletions.push(command);
    return this.deleteAnswer();
  }

  async changeCountry(command: ChangeCountryCommand): Promise<void> {
    this.countries.push(command.countryCode);
    return this.countryAnswer();
  }

  async confirmEmail(command: ConfirmEmailCommand): Promise<void> {
    this.confirmedTokens.push(command.token);
    return this.confirmAnswer();
  }

  async changeUiLanguage(command: ChangeUiLanguageCommand): Promise<void> {
    this.uiLanguages.push(command.uiLanguage);
    return this.uiLanguageAnswer();
  }

  async requestOtp(command: RequestOtpCommand): Promise<RequestOtpResponse> {
    this.requested.push(command);
    return this.requestAnswer();
  }

  async verifyOtp(command: VerifyOtpCommand): Promise<VerifyOtpResponse> {
    this.verified.push(command);
    return this.verifyAnswer();
  }

  async logOut(): Promise<void> {
    this.logOutCalls += 1;
    return this.logOutAnswer();
  }
}
