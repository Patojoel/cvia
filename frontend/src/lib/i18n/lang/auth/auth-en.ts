import type { authFrLang } from "./auth-fr";

export const authEnLang: Record<keyof typeof authFrLang, string> = {
  "auth.slide1.title": "Your master CV, written once",
  "auth.slide1.body":
    "Answer simple questions or import an old CV. It becomes the base for every application.",
  "auth.slide2.title": "A CV tailored to each job offer",
  "auth.slide2.body":
    "Paste the link, a screenshot or the text of an offer: your CV highlights what the recruiter is looking for.",
  "auth.slide3.title": "Pay as you go, with Mobile Money",
  "auth.slide3.body":
    "No subscription. 5 free credits once your number is verified, then top up with Mobile Money or a card.",
  "auth.carousel.label": "What CV IA does",
  "auth.carousel.goTo": "Show slide {index}",
  "auth.carousel.previous": "Previous slide",
  "auth.carousel.next": "Next slide",

  "auth.welcome.title": "Welcome to CV IA",
  "auth.welcome.language": "App language",
  "auth.welcome.start": "Get started",
  "auth.welcome.skip": "Skip",
  "auth.welcome.next": "Next",
  "auth.welcome.gift": "5 free credits once your number is verified",

  "auth.steps.label": "Sign-in steps",
  "auth.steps.phone": "Your number",
  "auth.steps.phoneHint": "To sign in or create your account",
  "auth.steps.code": "The code you receive",
  "auth.steps.codeHint": "6 digits, on your phone",
  "auth.steps.space": "Your space",
  "auth.steps.spaceHint": "Create your CV and tailor it to offers",
  "auth.steps.progress": "Step {current} of {total}",

  "auth.phone.title": "Enter your number",
  "auth.phone.subtitle":
    "We send you a code to sign in. If you do not have an account yet, it is created.",
  "auth.phone.country": "Country",
  "auth.phone.number": "Phone number",
  "auth.phone.placeholder": "6 12 34 56 78",
  "auth.phone.channel": "Receive the code by",
  "auth.phone.channelSms": "SMS",
  "auth.phone.channelWhatsapp": "WhatsApp",
  "auth.phone.whatsappHint":
    "The code arrives on WhatsApp: this number must be registered there.",
  "auth.phone.submit": "Get the code",
  "auth.phone.invalid":
    "This number does not match the format of the selected country. Check the number or the country.",
  "auth.phone.or": "or",
  "auth.phone.google": "Continue with Google",
  "auth.phone.consent":
    "By continuing, you accept the terms of use and the privacy policy.",

  "auth.otp.title": "Enter the code you received",
  "auth.otp.subtitle": "6-digit code sent by {channel} to {phone}.",
  "auth.otp.digit": "Digit {index} of 6",
  "auth.otp.changeNumber": "Change the number",
  "auth.otp.resendIn": "Resend the code in {seconds} s",
  "auth.otp.resend": "Resend the code",
  "auth.otp.submit": "Confirm",
  "auth.otp.validity": "The code is valid for 5 minutes.",

  "auth.phone.consentLabel":
    "I accept the terms of use and the privacy policy.",
  "auth.phone.consentRequired":
    "Tick the box to accept the terms before you continue.",
  "auth.phone.referralToggle": "I have a referral code",
  "auth.phone.referralLabel": "Referral code (optional)",
  "auth.phone.referralInvalid":
    "The referral code only contains letters and digits (32 at most).",
  "auth.phone.sending": "Sending the code…",
  "auth.phone.countriesError":
    "The list of countries could not be loaded. Check your connection, then try again.",
  "auth.otp.verifying": "Checking…",
  "auth.otp.resent": "A new code has just been sent.",

  // API refusals (business code), with what to do next
  "auth.errors.COUNTRY_NOT_AVAILABLE":
    "CV IA is not open in this country yet. Choose another country.",
  "auth.errors.PHONE_NUMBER_INVALID":
    "This number does not match the format of the selected country. Check the number or the country.",
  "auth.errors.OTP_CHANNEL_UNAVAILABLE":
    "This delivery method is no longer available in this country. Reload the page, then try again.",
  "auth.errors.TERMS_NOT_ACCEPTED":
    "The terms have changed. Tick the box to accept the new version.",
  "auth.errors.OTP_RESEND_TOO_EARLY":
    "A code has just been sent. Wait {seconds} s before asking for another one.",
  "auth.wait":
    "{hours, plural, =0 {{minutes, plural, =0 {a few minutes} other {# min}}} one {# hour} other {# hours}}",
  "auth.errors.OTP_TOO_MANY_REQUESTS":
    "Too many codes requested for this number. Try again in {wait}.",
  "auth.errors.OTP_DAILY_BUDGET_REACHED":
    "We cannot send more codes right now. Try again in {wait}, or sign in with Google.",
  "auth.errors.PHONE_NUMBER_LOCKED":
    "Too many wrong codes. This number is blocked for {wait}, then you can ask for a new code.",
  "auth.errors.OTP_DELIVERY_FAILED":
    "The code could not be sent. Check that this number is on WhatsApp, then try again in a moment.",
  "auth.errors.OTP_SENDING_CLOSED":
    "WhatsApp codes are not open yet. To sign in, use Google.",
  "auth.errors.OTP_INVALID":
    "{remaining, plural, one {Wrong code. You have # attempt left.} other {Wrong code. You have # attempts left.}}",
  "auth.errors.OTP_EXPIRED": "This code has expired. Ask for a new code.",
  "auth.errors.OTP_NO_LONGER_VALID":
    "This code is no longer valid. Ask for a new code.",
  "auth.errors.EMAIL_ALREADY_USED":
    "An account already uses this email. Sign in with your phone number.",
  "auth.errors.GOOGLE_EMAIL_NOT_VERIFIED":
    "Your Google address is not verified. Verify it with Google or sign in with your number.",
  "auth.errors.GOOGLE_STATE_INVALID":
    "The Google sign-in was interrupted. Start again.",
  "auth.errors.GOOGLE_UNAVAILABLE":
    "Google is not responding right now. Try again or sign in with your number.",
  "auth.errors.GOOGLE_CANCELLED":
    "Google sign-in cancelled. You can start again or use your number.",
  "auth.errors.TOO_MANY_REQUESTS":
    "Too many attempts from this network. Try again in {wait}.",
  "auth.errors.SIGN_IN_CONFLICT":
    "Two sign-ins arrived at the same time. Start again.",
  "auth.errors.INVALID_REQUEST":
    "The sign-in could not start. Reload the page, then start again.",
  "auth.errors.EMAIL_INVALID":
    "This email address is not valid. Please check it.",
  "auth.errors.EMAIL_ALREADY_VERIFIED":
    "Your account already has a verified email.",
  "auth.errors.EMAIL_TAKEN":
    "This address is already verified on another account. Use another address.",
  "auth.errors.EMAIL_LINK_INVALID":
    "This link is no longer valid. Request a new link from your profile.",
  "auth.errors.EMAIL_LINK_EXPIRED":
    "This link has expired (24 hours). Request a new link from your profile.",
  "auth.errors.EMAIL_DELIVERY_FAILED":
    "The email could not be sent. Try again in a few minutes.",
  "auth.errors.PHONE_NUMBER_ALREADY_SET":
    "Your account already has a phone number.",
  "auth.errors.PHONE_NUMBER_TAKEN":
    "This number is already used by another account. Sign out, then sign in with this number.",
  "auth.errors.ACCOUNT_DELETED":
    "Your account is deleted. All its data will be erased within 30 days.",
  "auth.errors.ACCOUNT_DELETION_PENDING":
    "This account is being deleted. It can no longer be used.",
  "auth.errors.SIGN_IN_REQUIRED":
    "Your session has expired. Sign in, then try again.",
  "auth.errors.DELETION_REQUIRES_GOOGLE":
    "Your account has no phone number. Confirm the deletion with Google.",
  "auth.errors.GOOGLE_ACCOUNT_MISMATCH":
    "This is not the Google account linked to your account. Try again with the right Google account.",
  "auth.errors.GOOGLE_ALREADY_LINKED":
    "A Google account is already linked to your account.",
  "auth.errors.GOOGLE_ACCOUNT_TAKEN":
    "This Google account is already linked to another account. Choose another Google account.",
  "auth.errors.COUNTRY_CHANGE_TOO_SOON":
    "You changed country less than 30 days ago. Try again later.",
  "auth.errors.PAYMENT_PENDING":
    "A payment is still waiting for the operator's answer. Try again in a few minutes.",

  "auth.emailConfirm.checking": "Confirming your email…",
  "auth.emailConfirm.successTitle": "Email confirmed",
  "auth.emailConfirm.successBody":
    "Your address is now verified on your account.",
  "auth.emailConfirm.failedTitle": "Email not confirmed",
  "auth.emailConfirm.missingToken":
    "This link is incomplete. Open the link from your email again.",
  "auth.emailConfirm.open": "Open CV IA",

  // Top bar
  "auth.back": "Back",
};
