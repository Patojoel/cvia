import type { Country } from "./Country";
import { isValidNationalNumber } from "./phoneNumber";
import { isValidReferralCode } from "./referralCode";

export interface SignInFormInput {
  country: Country | undefined;
  nationalNumber: string;
  consent: boolean;
  referralCode: string;
}

/** Ce qui empêche de continuer, champ par champ (E02). */
export interface SignInProblems {
  phone: boolean;
  consent: boolean;
  referralCode: boolean;
}

export const signInProblems = ({
  country,
  nationalNumber,
  consent,
  referralCode,
}: SignInFormInput): SignInProblems => ({
  phone: !country || !isValidNationalNumber(country, nationalNumber),
  consent: !consent,
  referralCode: referralCode !== "" && !isValidReferralCode(referralCode),
});

/** UC-002 : le code part quand tout va. */
export const canSendCode = (problems: SignInProblems): boolean =>
  !problems.phone && !problems.consent && !problems.referralCode;

/** UC-004 : Google ne demande pas le numéro, mais toujours l'accord. */
export const canStartGoogle = (problems: SignInProblems): boolean =>
  !problems.consent && !problems.referralCode;
