import type { alertsFrLang } from "./alerts-fr";

export const alertsEnLang: Record<keyof typeof alertsFrLang, string> = {
  "crumb.alerts": "My alerts",
  "crumb.newAlert": "New alert",
  "crumb.editAlert": "Edit alert",

  "alerts.row.title": "Alerts and reminders",
  "alerts.row.hint": "New jobs and deadlines",
  "alerts.entry.title": "Get job offers every day",
  "alerts.entry.these": "Get these offers every day",
  "alerts.entry.hint": "Free",

  "alerts.create": "Create an alert",
  "alerts.created": "Your first offers arrive tomorrow morning.",
  "alerts.empty":
    "Every day, get the new offers that are close to your CV. It is free.",
  "alerts.noCv":
    "To get offers that fit you, we need your CV first. Creating it is free.",
  "alerts.wholeCountry": "The whole country",

  "alerts.deadlines.heading": "Send soon",
  "alerts.deadlines.before": "Before {date}",

  "alerts.offers.heading": "New offers",
  "alerts.offers.none": "Nothing new yet. New offers arrive in the morning.",
  "alerts.offers.tailor": "Tailor my CV",
  "alerts.levels.very_close": "Very close to your CV",
  "alerts.levels.close": "Close to your CV",

  "alerts.mine.heading": "My alerts",
  "alerts.mine.edit": "Edit",
  "alerts.mine.stop": "Stop",
  "alerts.mine.full":
    "You have {max} alerts, the maximum. Stop one to create another.",
  "alerts.stop.title": "Stop the “{job}” alert?",
  "alerts.stop.body": "The offers it found are deleted too.",
  "alerts.stop.confirm": "Stop the alert",
  "alerts.stop.keep": "Keep it",

  "alerts.notify.heading": "Get notified",
  "alerts.notify.hint":
    "One message a day at most, on this phone, when there is something new.",
  "alerts.notify.button": "Notify me",
  "alerts.notify.install":
    "On iPhone, add the app to your home screen (Share button), then open it to get notifications.",
  "alerts.notify.denied":
    "Notifications are blocked. Allow them for this site in your browser or phone settings.",
  "alerts.notify.failed":
    "We could not turn on notifications. Close the app, open it again, then retry.",
  "alerts.notify.noEmail":
    "Add an email address and confirm it: we will write to you when there are new offers.",
  "alerts.notify.addEmail": "Add an email",
  "alerts.notify.reminders": "Remind me 2 days before a deadline",

  "alerts.form.contract": "Which contract?",
  "alerts.form.level": "Which offers?",
  "alerts.form.levels.close": "Close and very close",
  "alerts.form.levels.very_close": "Very close only",
  "alerts.form.levelHint":
    "Offers are compared with your CV. With “very close”, you get fewer offers.",
  "alerts.form.create": "Create the alert, free",
  "alerts.form.save": "Save",
  "alerts.form.back": "See my alerts",

  "alerts.contracts.any": "All contracts",
  "alerts.contracts.cdi": "Permanent",
  "alerts.contracts.cdd": "Fixed term",
  "alerts.contracts.internship": "Internship",
  "alerts.contracts.freelance": "Freelance",
  "alerts.contracts.temporary": "Temporary",

  "alerts.errors.JOB_ALERT_LIMIT":
    "You already have 3 alerts. Stop one to create another.",
  "alerts.errors.JOB_ALERT_INVALID":
    "Choose a contract and a match level from the list, then try again.",
  "alerts.errors.JOB_ALERT_NOT_FOUND": "This alert or offer no longer exists.",
  "alerts.errors.GLOBAL_CV_NOT_FOUND": "Create your CV first, then your alert.",
  "alerts.errors.PUSH_SUBSCRIPTION_INVALID":
    "This browser cannot receive notifications. Try Chrome.",
  "alerts.errors.JOB_OFFER_DAILY_LIMIT":
    "You added 20 offers today. Come back tomorrow to open more.",
  "alerts.errors.TOO_MANY_REQUESTS":
    "Too many requests in a short time. Wait a moment, then try again.",
  "alerts.offers.free": "Up to {count} free offers a day.",
  "alerts.others.title":
    "{count, plural, one {more offer is waiting for you} other {more offers are waiting for you}}",
  "alerts.others.help":
    "They match the job and place of your alert. We compare them with your CV as soon as you take them.",
  "alerts.mine.waiting": "Waiting: we do not have offers in this country yet.",
};
