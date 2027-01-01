import type { pagesFrLang } from "./pages-fr";

export const pagesEnLang: Record<keyof typeof pagesFrLang, string> = {
  "common.soon": "Coming soon",
  "common.free": "Free",

  "pages.home.heroTitle": "A CV tailored to every offer",
  "pages.home.phoneReminder.title": "Add your phone number",
  "pages.home.phoneReminder.body":
    "You will need it to receive your free credits and to pay.",
  "pages.home.phoneReminder.action": "Add my number",
  "pages.home.balance.value":
    "{count, plural, one {# credit} other {# credits}}",
  "pages.home.welcomeBonus.title":
    "{count, plural, one {# free credit to get started} other {# free credits to get started}}",
  "pages.home.welcomeBonus.body":
    "They are valid until {date}. Use them for your first tailored CV.",
  "pages.home.stepsTitle": "How it works",
  "pages.home.step1.title": "Create your master CV",
  "pages.home.step1.body":
    "Answer simple questions, one per screen, or import an old CV. Your progress is saved at every step.",
  "pages.home.step2.title": "Add a job offer",
  "pages.home.step2.body":
    "Paste the link, send a screenshot or paste the text of the offer. You see your match score before paying.",
  "pages.home.step3.title": "Get your tailored CV",
  "pages.home.step3.body":
    "CV IA picks and rewords your experience to fit the offer. Your master CV stays unchanged.",

  "pages.cvs.title": "Create your master CV",
  "pages.cvs.description":
    "It is the base of all your tailored CVs. Choose how to start.",
  "pages.cvs.guided.title": "Create my CV",
  "pages.cvs.import.title": "I already have a CV",

  "pages.offer.intro": "How do you want to add the offer?",
  "pages.offer.link.tab": "Link",
  "pages.offer.link.title": "Paste the link of the offer",
  "pages.offer.link.body":
    "The offer is read in a few seconds. If the page cannot be read, you can send a screenshot or the text instead.",
  "pages.offer.capture.tab": "Screenshot",
  "pages.offer.capture.title": "Send a screenshot or a photo",
  "pages.offer.capture.body": "JPG, PNG or WEBP image, up to 10 MB.",
  "pages.offer.text.tab": "Text",
  "pages.offer.text.title": "Paste the text of the offer",
  "pages.offer.text.body": "Up to 15,000 characters.",
  "pages.offer.cta": "Analyse the offer",

  "pages.credits.balanceLabel": "Available balance",
  "pages.credits.balanceValue":
    "{count, plural, one {# credit} other {# credits}}",
  "pages.credits.packs.title": "Top up",
  "pages.credits.packs.credits":
    "{count, plural, one {# credit} other {# credits}}",
  "pages.credits.packs.uses.tailoredCvs":
    "{count, plural, one {# tailored CV} other {# tailored CVs}}",
  "pages.credits.packs.uses.jobSearches":
    "{count, plural, one {or # job search} other {or # job searches}}",
  "pages.credits.packs.featured": "Most chosen",
  "pages.credits.packs.perCredit": "{price} per credit",
  "pages.credits.packs.choose": "Choose",
  "pages.credits.packs.kept":
    "One payment, no subscription. Credits you buy have no end date.",
  "pages.credits.payment.change": "Change",
  "pages.credits.payment.balanceAfter": "Balance after payment",
  "pages.credits.payment.total": "To pay",
  "pages.credits.payment.timeLeft": "Time left to approve",
  "pages.credits.packs.closed": "Top-up is not open in your country yet.",
  "pages.credits.packs.recheck": "Check again",
  "pages.credits.historyTitle": "History",
  "pages.credits.historyEmpty":
    "No activity yet. Your free credits arrive as soon as your number is verified.",
  "pages.credits.kinds.welcome_bonus": "Welcome credits",
  "pages.credits.kinds.referral_bonus": "Referral",
  "pages.credits.kinds.adjustment": "Correction by support",
  "pages.credits.kinds.expiry": "Free credits expired",
  "pages.credits.kinds.debit": "Credits used",
  "pages.credits.kinds.refund": "Credits returned",
  "pages.credits.offeredReminder":
    "Including {count, plural, one {# free credit} other {# free credits}} to use before {date}",
  "pages.credits.kinds.other": "Credit activity",
  "pages.credits.expiresOn": "Expire on {date}",
  "pages.credits.faqTitle": "Frequently asked questions",
  "pages.credits.faq.what.q": "What are credits for?",
  "pages.credits.faq.what.a":
    "They pay for actions done by the AI, such as creating a tailored CV. The price is shown on each button, before you confirm.",
  "pages.credits.faq.free.q": "What is free?",
  "pages.credits.faq.free.a":
    "Your master CV score, the match score with an offer, manual edits and the PDF of a CV you already paid for.",
  "pages.credits.faq.fail.q": "What if the generation fails?",
  "pages.credits.faq.fail.a":
    "Credits are reserved when you start and only charged if everything works. Otherwise, they are returned to you automatically.",
  "pages.credits.faq.topUp.q": "How do I top up?",
  "pages.credits.faq.topUp.a":
    "Choose a pack and your Mobile Money operator, then approve with your secret code on your phone. Prices are those of your country.",
  "pages.credits.kinds.purchase": "Credit purchase",
  "pages.credits.payment.title": "Your top-up",
  "pages.credits.payment.method": "Pay with",
  "pages.credits.payment.methods.mtn_momo": "MTN MoMo",
  "pages.credits.payment.methods.orange_money": "Orange Money",
  "pages.credits.payment.methods.moov_money": "Moov Money",
  "pages.credits.payment.methods.wave": "Wave",
  "pages.credits.payment.methods.free_money": "Free Money",
  "pages.credits.payment.methods.other": "Mobile Money",
  "pages.credits.payment.payer": "Paying number",
  "pages.credits.payment.payerHint":
    "This phone receives the approval request. It can be different from yours.",
  "pages.credits.payment.payerInvalid": "Enter a {length}-digit number.",
  "pages.credits.payment.submit": "Pay {price}",
  "pages.credits.payment.sending": "Sending the request…",
  "pages.credits.payment.packNotFound":
    "This pack is no longer offered in your country. Choose another one.",
  "pages.credits.payment.noMethod":
    "Mobile Money payment is not open in your country yet.",
  "pages.credits.payment.phoneRequired":
    "To top up, first add your phone number and verify it.",
  "pages.credits.payment.addPhone": "Add my number",
  "pages.credits.payment.backToPacks": "See the packs",
  "pages.credits.payment.pending.title": "Approve the payment on your phone",
  "pages.credits.payment.pending.body":
    "A {price} request is on its way to your {method} account. Approve it with your PIN. This page updates by itself.",
  "pages.credits.payment.confirmed.title": "Payment received",
  "pages.credits.payment.confirmed.body":
    "{count, plural, one {# credit reaches} other {# credits reach}} your balance in a few seconds.",
  "pages.credits.payment.failed.title": "Payment declined",
  "pages.credits.payment.failed.body":
    "Nothing was added. Check your Mobile Money balance, then try again.",
  "pages.credits.payment.expired.title": "No answer from the operator",
  "pages.credits.payment.expired.body":
    "The request was not approved in time. If you paid anyway, your credits arrive as soon as the operator answers.",
  "pages.credits.payment.seeCredits": "See my credits",
  "pages.credits.payment.retry": "Try again",

  "pages.profile.creditsHint": "Top up, see what I spent",
  "pages.profile.preferences": "Preferences",
  "pages.profile.language": "Language",
  "pages.profile.theme": "Theme",
  "pages.profile.account": "Account",
  "pages.profile.country": "Country",
  "pages.profile.countryChanged":
    "Country changed. Packs and payment methods follow this country.",
  "pages.profile.countryHint": "At most one change every 30 days",
  "pages.profile.google": "Google account",
  "pages.profile.googleLinked": "Linked",
  "pages.profile.googleLink": "Link",
  "pages.profile.googleLinkedNotice":
    "Google account linked. You can now sign in with Google.",
  "pages.profile.deleteSheet.title": "Delete your account",
  "pages.profile.deleteSheet.description":
    "The account is blocked at once and cannot be restored. Your CVs, letters, credits and payments are erased within 30 days.",
  "pages.profile.deleteSheet.sendCode": "Get the code by {channel}",
  "pages.profile.deleteSheet.sending": "Sending…",
  "pages.profile.deleteSheet.codeSent":
    "Code sent to {phone}. It deletes your account: do not share it with anyone.",
  "pages.profile.deleteSheet.confirm": "Delete for good",
  "pages.profile.deleteSheet.deleting": "Deleting…",
  "pages.profile.deleteSheet.withGoogle": "Confirm with Google",
  "pages.profile.deleteSheet.googleHint":
    "Your account has no phone number: sign in again with Google to confirm.",
  "pages.profile.deleteSheet.cancel": "Cancel",
  "pages.profile.email": "Email",
  "pages.profile.phone": "Phone number",
  "pages.profile.notSet": "Not set",
  "pages.profile.emailAdd": "Add an email",
  "pages.profile.phoneAdd": "Add a number",
  "pages.profile.phoneSheet.title": "Your phone number",
  "pages.profile.phoneSheet.description":
    "We send a code to this number to check that it is yours.",
  "pages.profile.phoneSheet.submit": "Get the code",
  "pages.profile.phoneSheet.sending": "Sending…",
  "pages.profile.emailPending": "Waiting for confirmation",
  "pages.profile.emailSheet.title": "Your email",
  "pages.profile.emailSheet.description":
    "We send a link to this address. Open it within 24 hours to confirm it.",
  "pages.profile.emailSheet.label": "Email address",
  "pages.profile.emailSheet.invalid": "Enter a valid email address.",
  "pages.profile.emailSheet.submit": "Send the link",
  "pages.profile.emailSheet.sent":
    "Link sent to {email}. Open it within 24 hours. Nothing received? Check your spam folder.",
  "pages.profile.emailSheet.tooMany":
    "You have requested too many links. Try again in an hour.",
  "pages.profile.logOut": "Sign out",
  "pages.profile.esco":
    "This service uses the ESCO classification of the European Commission. Our list of trades is an adapted version of it.",
  "pages.profile.logOutHint": "On this phone only",
  "pages.profile.data": "My data",
  "pages.profile.export": "Download my data",
  "pages.profile.exportHint": "CVs, offers, credits and photos in one file",
  "pages.profile.exportFile": "my-data-cv-ia.zip",
  "pages.profile.exportDone":
    "The file with your data is in your downloads. Keep it to yourself.",
  "pages.profile.delete": "Delete my account",
  "pages.profile.deleteHint": "Blocked at once, erased within 30 days",

  "pages.notFound.title": "Page not found",
  "pages.notFound.description": "This link does not lead to any page.",
  "pages.notFound.cta": "Back to home",
  "pages.home.link.placeholder": "Paste a job offer link",
  "pages.home.link.submit": "Analyse the offer, free",
  "pages.home.link.empty": "Paste a job offer link first.",
  "pages.home.link.invalid":
    "This link does not look valid. It starts with http:// or https://.",
  "pages.home.tiles.globalCv.none": "To create",
  "pages.home.tiles.globalCv.score": "Score {score}",
  "pages.home.tiles.cvs.count":
    "{count, plural, =0 {No tailored CV} one {# tailored CV} other {# tailored CVs}}",
  "pages.home.tiles.capture": "Photo of an offer",
  "pages.home.tiles.text": "Paste the offer",
  "pages.home.tiles.alerts": "Alerts",
  "pages.home.tiles.alertsHint": "Daily offers",
  "pages.home.tiles.referral": "Refer",
  "pages.home.tiles.referralHint": "Free credits",
  "pages.home.latest.title": "Latest tailored CVs",
  "pages.home.latest.all": "See all",
  "pages.home.globalCvTitle": "My main CV",
  "pages.credits.payment.packName": "{name} pack",
};
