import type { jobSearchesFrLang } from "./job-searches-fr";

export const jobSearchesEnLang: Record<keyof typeof jobSearchesFrLang, string> =
  {
    "crumb.findOffers": "Find job offers",

    "jobSearches.card.title": "Find job offers for me",
    "jobSearches.card.body": "{count} offers for {price}, based on your CV",
    "jobSearches.newOffer.haveOne": "You already have an offer",

    "jobSearches.recent.heading": "Your searches",
    "jobSearches.recent.title": "{job} in {town}",
    "jobSearches.recent.searching": "Still searching",
    "jobSearches.recent.ready":
      "{count, plural, one {# offer} other {# offers}}, {when}",
    "jobSearches.recent.none": "Nothing new, credits refunded",
    "jobSearches.recent.failed": "Search stopped, credits refunded",
    "jobSearches.recent.more": "See {count} more",

    "jobSearches.form.with": "Search with",
    "jobSearches.form.globalCv": "Main CV",
    "jobSearches.form.tailoredCv": "Tailored CV",
    "jobSearches.form.whichCv": "Which tailored CV?",
    "jobSearches.form.noTailoredCv":
      "You have no tailored CV ready yet. Search with your main CV.",
    "jobSearches.form.job": "Job",
    "jobSearches.form.otherJob": "Another job? Write it here",
    "jobSearches.form.jobExample": "For example: stock manager",
    "jobSearches.form.where": "Where?",
    "jobSearches.form.otherTown": "Your town is not listed? Write it here",
    "jobSearches.form.townExample": "For example: Bafoussam",
    "jobSearches.form.wholeCountry": "All of {country}",
    "jobSearches.form.privacy":
      "Only the job, the place and your criteria are sent to an external search service, never your name or your CV.",
    "jobSearches.form.submit": "Search",
    "jobSearches.form.missing":
      "You need {count, plural, one {# more credit} other {# more credits}} to search.",
    "jobSearches.form.noCv":
      "To search offers that suit you, we need your CV first. Creating it is free.",
    "jobSearches.form.createCv": "Create my CV",
    "jobSearches.form.closed":
      "Job search is not available right now. You can still add an offer you have.",
    "jobSearches.form.closedUntil":
      "Job search reopens on {date}. You can still add an offer you have.",
    "jobSearches.form.pasteOffer": "Add an offer",

    "jobSearches.place.town": "in {town}",
    "jobSearches.place.country": "across the country ({country})",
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
    "jobSearches.levels.unranked": "Newest first",

    "jobSearches.shortOffer.title": "This ad is very short",
    "jobSearches.shortOffer.body":
      "It is not enough to tailor a CV well. Open the ad, copy its full text, then paste it.",
    "jobSearches.shortOffer.paste": "Paste the full text",
    "jobSearches.shortOffer.continue": "Continue anyway",
    "jobSearches.seeAd": "See the ad",

    "jobSearches.none.title": "No new {job} offer {place}",
    "jobSearches.failed.title": "The search did not finish",
    "jobSearches.refunded":
      "{cost, plural, one {Your # credit is refunded.} other {Your # credits are refunded.}}",
    "jobSearches.remaining": "You have {balance} left.",
    "jobSearches.changeJob": "Change the job",

    "jobSearches.errors.JOB_SEARCH_INVALID":
      "Write a job and a town in plain words, with no number or address. Dates go back 2 months at most.",
    "jobSearches.errors.JOB_SEARCH_DAILY_LIMIT":
      "You ran 10 searches today. Come back tomorrow.",
    "jobSearches.errors.JOB_SEARCH_ELSEWHERE_CLOSED":
      "Job search is closed for now. No credit is taken. You can add an offer you have.",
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
      "The limit is 300 offers in 30 days. Ask for fewer, try again in a few days, or paste an offer you found elsewhere.",
    "jobSearches.errors.JOB_SEARCH_EMPTY_LIMIT":
      "Too many searches found nothing or are still running. Try again later, with a more common job or the whole country.",
    "jobSearches.reusedEmpty":
      "This is the same search as earlier: no credit was taken this time.",
    "jobSearches.errors.AI_TOO_MANY_REJECTIONS":
      "Too many requests were rejected today. No credit was taken. Try again tomorrow.",
    "jobSearches.recent.titleWide": "{job}, {place}",
    "jobSearches.recent.remote": "Remote, {detail}",
    "jobSearches.form.cvJobs": "Jobs from your CV",
    "jobSearches.form.country": "Country",
    "jobSearches.form.searchCountry": "Search a country",
    "jobSearches.form.noCountryFound": "No country with this name.",
    "jobSearches.form.town": "Town",
    "jobSearches.form.allTowns": "All towns",
    "jobSearches.form.searchTown": "Search a town",
    "jobSearches.form.noTownFound": "No town with this name. Write it below.",
    "jobSearches.form.noCityList":
      "The list of towns did not load. Write your town below.",
    "jobSearches.form.citiesSource": "Towns: GeoNames",
    "jobSearches.form.useTown": "Use this town",
    "jobSearches.form.remote": "Remote",
    "jobSearches.form.remoteHint": "Only jobs you can do from home",
    "jobSearches.form.howMany": "How many offers?",
    "jobSearches.form.offers": "{count} offers",
    "jobSearches.form.payFound": "You only pay for the offers found.",
    "jobSearches.countries.mine": "Your country",
    "jobSearches.countries.centralAfrica": "Central Africa",
    "jobSearches.countries.westAfrica": "West Africa",
    "jobSearches.countries.restOfAfrica": "Rest of Africa",
    "jobSearches.countries.restOfWorld": "Rest of the world",
    "jobSearches.period.title": "Ads published",
    "jobSearches.period.today": "Today",
    "jobSearches.period.week": "Last 7 days",
    "jobSearches.period.month": "Last 30 days",
    "jobSearches.period.custom": "Exact dates",
    "jobSearches.period.customHint": "Day, range or month",
    "jobSearches.period.start": "From",
    "jobSearches.period.end": "To",
    "jobSearches.period.range": "{from} to {to}",
    "jobSearches.period.on": "On {dates}",
    "jobSearches.period.from": "From {dates}",
    "jobSearches.period.pickDay": "Choose a day",
    "jobSearches.period.limit": "The last 2 months at most.",
    "calendar.previous": "Previous month",
    "calendar.next": "Next month",
    "calendar.wholeMonth": "All of {month}",
    "jobSearches.place.worldwide": "Anywhere in the world",
    "jobSearches.place.worldwideIn": "anywhere in the world",
    "jobSearches.results.lastMonth": "from the last 30 days",
    "jobSearches.results.publishedOn": "published on {dates}",
    "jobSearches.results.publishedFrom": "published from {dates}",
    "jobSearches.results.remoteOnly": "remote",
    "jobSearches.results.remote": "Remote",
    "jobSearches.results.undated": "No date given",
    "jobSearches.results.partial":
      "{found, plural, one {# offer} other {# offers}} found out of {requested}: {taken, plural, one {# credit taken} other {# credits taken}}, {refunded} refunded.",
    "jobSearches.none.body":
      "No ad for this period, or only ads you already have.",
    "jobSearches.count.ready":
      "{job} {count, plural, one {offer} other {offers}} ready {place}",
    "jobSearches.count.residents":
      "{count, plural, one {# is} other {# are}} only for citizens and residents of this country.",
    "jobSearches.count.thenElsewhere": "You can then look for more elsewhere.",
    "jobSearches.count.none": "{job} offers {place}",
    "jobSearches.count.nothingToPay": "You have nothing to pay.",
    "jobSearches.count.known": "You already have all these offers",
    "jobSearches.count.knownBody":
      "Nothing new for this search. Looking at your offers again is free.",
    "jobSearches.count.widerTitle": "If you search wider",
    "jobSearches.count.wider":
      "{place}: {count, plural, one {# offer} other {# offers}}",
    "jobSearches.count.twoMonths": "Last 2 months",
    "jobSearches.count.unknown":
      "Here, the number of offers is not known in advance",
    "jobSearches.count.unknownBody": "The search can take 2 minutes.",
    "jobSearches.count.closed": "{country}: the search is closed for now",
    "jobSearches.count.closedUntil": "{country}: the search reopens on {date}",
    "jobSearches.count.closedBody":
      "The number of searches there is limited every month. No credit is taken.",
    "jobSearches.count.openNow": "Open now",
    "jobSearches.form.allOffers":
      "{count, plural, one {The offer} other {All # offers}}",
    "jobSearches.form.see": "See the offers",
    "jobSearches.form.seeAll":
      "{count, plural, one {See the offer} other {See all # offers}}",
    "jobSearches.form.seeSome": "See {count} offers",
    "jobSearches.form.elsewhere": "Search elsewhere",
    "jobSearches.form.reopen": "See these offers again",
    "jobSearches.form.needsJob":
      "Write a job title to see how many offers are waiting for you.",
    "jobSearches.form.freeCount": "Counting the offers is free.",
    "jobSearches.price.max": "{price} at most",
    "jobSearches.ranking.running": "We are comparing them with your CV",
    "jobSearches.ranking.runningHint":
      "A few seconds. You can already read the offers.",
    "jobSearches.ranking.failed": "Sorting by your CV did not work",
    "jobSearches.ranking.failedHint": "Your offers are here, sorted by date.",
    "jobSearches.ranking.retry": "Try again, free",
    "jobSearches.elsewhere.title": "Some are missing to reach {total}",
    "jobSearches.elsewhere.body":
      "We can look for {count, plural, one {# more} other {# more}} on other sites. Whatever is not found is given back.",
    "jobSearches.elsewhere.running": "We are looking for more offers elsewhere",
    "jobSearches.elsewhere.runningHint":
      "Two minutes at most. You can leave this screen.",
    "jobSearches.elsewhere.found":
      "{found, plural, one {# more offer} other {# more offers}}. In total, {total} offers for {price, plural, one {# credit} other {# credits}}.{refunded, plural, =0 {} one { # credit is given back.} other { # credits are given back.}}",
    "jobSearches.elsewhere.nothing":
      "Nothing more elsewhere.{refunded, plural, =0 {} one { Your # credit is given back.} other { Your # credits are given back.}}",
    "jobSearches.elsewhere.failed":
      "The search elsewhere did not work.{refunded, plural, =0 {} one { Your # credit is given back.} other { Your # credits are given back.}}",
    "jobSearches.results.residents": "Only for citizens and residents",
    "jobSearches.errors.JOB_SEARCH_NOTHING_NEW":
      "There are no new offers left for this search. No credit is taken. Change the town or the period.",
    "jobSearches.errors.JOB_SEARCH_ELSEWHERE_DONE":
      "This search was already completed elsewhere. No credit is taken.",
    "jobSearches.errors.JOB_SEARCH_RANKING_DONE":
      "Your offers are already sorted. Open this search again.",
    "jobSearches.errors.JOB_SEARCH_RANKING_LIMIT":
      "Sorting did not work this time either. Your offers are still here, newest first.",
    "jobSearches.errors.JOB_SEARCH_BUSY":
      "Many people are searching right now. No credit is taken. Try again in a moment.",
  };
