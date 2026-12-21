/** Code parrain accepté (même règle que l'API) : un code mal formé est écarté. */
export const REFERRAL_CODE_PATTERN = /^[A-Za-z0-9]{1,32}$/;

export const isValidReferralCode = (value: string): boolean =>
  REFERRAL_CODE_PATTERN.test(value);
