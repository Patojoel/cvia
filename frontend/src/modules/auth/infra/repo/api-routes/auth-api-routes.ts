/** Routes de l'API d'authentification (relatives à `VITE_API_BASE_URL`). */
export const authApiRoutes = {
  countries: "countries",
  me: "me",
  requestOtp: "auth/otp/request",
  verifyOtp: "auth/otp/verify",
  session: "auth/session",
  refreshSession: "auth/session/refresh",
  googleStart: "auth/google/start",
  uiLanguage: "me/ui-language",
  email: "me/email",
  confirmEmail: "auth/email/confirm",
  phoneNumberCode: "me/phone-number/code",
  phoneNumber: "me/phone-number",
  accountDeletionCode: "me/deletion/code",
  accountDeletion: "me/deletion",
  country: "me/country",
} as const;
