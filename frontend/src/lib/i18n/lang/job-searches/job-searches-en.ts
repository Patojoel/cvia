import type { jobSearchesFrLang } from "./job-searches-fr";

export const jobSearchesEnLang: Record<keyof typeof jobSearchesFrLang, string> =
  {
    "crumb.findOffers": "Find job offers",

    "jobSearches.card.title": "Find job offers for me",
    "jobSearches.card.body":
      "Based on your CV, for {cost, plural, one {# credit} other {# credits}}",
    "jobSearches.newOffer.haveOne": "You already have an offer",

    "jobSearches.recent.heading": "Your searches",
    "jobSearches.recent.title": "{job} in {town}",
    "jobSearches.recent.searching": "Still searching",
    "jobSearches.recent.ready":
      "{count, plural, one {# offer} other {# offers}}, {when}",
    "jobSearches.recent.none": "No offer, credits refunded",
    "jobSearches.recent.failed": "Search stopped, credits refunded",
    "jobSearches.recent.more": "See {count} more",

    "jobSearches.form.with": "Search with",
    "jobSearches.form.globalCv": "Main CV",
    "jobSearches.form.tailoredCv": "Tailored CV",
    "jobSearches.form.whichCv": "Which tailored CV?",
    "jobSearches.form.noTailoredCv":
      "You have no tailored CV ready yet. Search with your main CV.",
    "jobSearches.form.job": "Which job?",
    "jobSearches.form.otherJob": "Another job? Write it here",
    "jobSearches.form.jobExample": "For example: stock manager",
    "jobSearches.form.where": "Where?",
    "jobSearches.form.otherTown": "Another town? Write it here",
    "jobSearches.form.townExample": "For example: Bafoussam",
    "jobSearches.form.wholeCountry": "All of {country}",
    "jobSearches.form.privacy":
      "The job and the town are sent to an external search service, never your name or your CV.",
    "jobSearches.form.submit":
      "Search, {cost, plural, one {# credit} other {# credits}}",
    "jobSearches.form.refund": "No offer found: credits refunded",
    "jobSearches.form.missing":
      "You need {count, plural, one {# more credit} other {# more credits}} to search.",
    "jobSearches.form.noCv":
      "To search offers that suit you, we need your CV first. Creating it is free.",
    "jobSearches.form.createCv": "Create my CV",
    "jobSearches.form.closed":
      "Job search is not available right now. You can still add an offer you have.",
    "jobSearches.form.pasteOffer": "Add an offer",

    "jobSearches.place.town": "in {town}",
    "jobSearches.place.country": "across the country",
    "jobSearches.searching.title": "Searching {job} offers {place}",
    "jobSearches.searching.body":
      "One minute at most. You can leave this screen, the offers will wait for you.",

    "jobSearches.results.title": "Offers found",
    "jobSearches.results.summary":
      "{job} {count, plural, one {offer} other {offers}} {place}",
    "jobSearches.results.reused":
      "You already ran this search today, so it is free.",
    "jobSearches.results.uncompared":
      "We could not compare these offers with your CV. They are sorted by date.",
    "jobSearches.results.more": "See {count} more",
    "jobSearches.results.short": "Very short ad",
    "jobSearches.results.opened": "Already in my offers",
    "jobSearches.levels.very_close": "Very close",
    "jobSearches.levels.close": "Close",
    "jobSearches.levels.far": "Far",
    "jobSearches.levels.unranked": "By date",

    "jobSearches.shortOffer.title": "This ad is very short",
    "jobSearches.shortOffer.body":
      "It is not enough to tailor a CV well. Open the ad, copy its full text, then paste it.",
    "jobSearches.shortOffer.paste": "Paste the full text",
    "jobSearches.shortOffer.continue": "Continue anyway",
    "jobSearches.seeAd": "See the ad",

    "jobSearches.none.title": "No {job} offer {place} right now",
    "jobSearches.failed.title": "The search did not finish",
    "jobSearches.refunded":
      "{cost, plural, one {Your # credit is refunded.} other {Your # credits are refunded.}}",
    "jobSearches.remaining": "You have {balance} left.",
    "jobSearches.relaunch":
      "{label}, {cost, plural, one {# credit} other {# credits}}",
    "jobSearches.changeJob": "Change the job",

    "jobSearches.errors.JOB_SEARCH_INVALID":
      "Write a job and a town in plain words, with no number or address.",
    "jobSearches.errors.JOB_SEARCH_DAILY_LIMIT":
      "You ran 10 searches today. Come back tomorrow.",
    "jobSearches.errors.JOB_SEARCH_UNAVAILABLE":
      "Search is not available right now. No credit is taken. Try again later.",
    "jobSearches.errors.JOB_SEARCH_NOT_FOUND":
      "This search is no longer available. Run it again.",
    "jobSearches.errors.INSUFFICIENT_CREDITS":
      "Your balance is too low. Top up your credits, then try again.",
    "jobSearches.errors.GLOBAL_CV_NOT_FOUND":
      "Create your CV first, then search for offers.",
    "jobSearches.errors.TAILORED_CV_NOT_FOUND":
      "This tailored CV no longer exists. Choose another one.",
    "jobSearches.errors.JOB_OFFER_DAILY_LIMIT":
      "You added 20 offers today. Come back tomorrow to open more.",
    "jobSearches.errors.TOO_MANY_REQUESTS":
      "Too many requests in a short time. Wait a moment, then try again.",
    "jobSearches.errors.JOB_SEARCH_MONTHLY_LIMIT":
      "You have run 30 searches in 30 days. Try again in a few days, or paste an offer you found elsewhere.",
    "jobSearches.errors.JOB_SEARCH_EMPTY_LIMIT":
      "Three searches found nothing today. Try another job or another town tomorrow.",
    "jobSearches.reusedEmpty":
      "This is the same search as earlier: no credit was taken this time.",
    "jobSearches.errors.AI_TOO_MANY_REJECTIONS":
      "Too many requests were rejected today. No credit was taken. Try again tomorrow.",
  };
