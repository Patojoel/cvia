import type { offersFrLang } from "./offers-fr";

export const offersEnLang: Record<keyof typeof offersFrLang, string> = {
  "offers.new.linkLabel": "Job offer link",
  "offers.new.textLabel": "Job offer text",
  "offers.new.textCount": "{count} of {max} characters",
  "offers.new.chooseImage": "Choose an image",
  "offers.new.imageReady": "Image ready ({size} KB)",
  "offers.new.problems.link.invalid":
    "This is not a web address. Copy the full address, starting with https://",
  "offers.new.problems.link.empty": "Paste the job offer link.",
  "offers.new.problems.text.empty": "Paste the job offer text.",
  "offers.new.problems.text.tooShort":
    "This text is too short to be a job offer: paste the whole ad (at least 100 characters).",
  "offers.new.problems.text.tooLong":
    "This text is over 15,000 characters: keep only the ad.",
  "offers.new.problems.capture.empty": "Choose an image of the job offer.",
  "offers.new.problems.capture.type":
    "This file is not a JPG, PNG or WEBP image. Take a screenshot of the offer.",
  "offers.new.problems.capture.size":
    "This image is over 10 MB. Take a screenshot, which is lighter.",

  "offers.reading.title": "Reading the job offer",
  "offers.reading.body":
    "A few seconds. You can leave this page: reading goes on and the offer will be waiting for you.",
  "offers.failed.title": "We could not read the job offer",
  "offers.failed.link": "Paste the link",
  "offers.failed.capture": "Send a screenshot",
  "offers.failed.text": "Paste the text",
  "offers.blocked.title": "This link cannot be read automatically",
  "offers.blocked.body":
    "Some websites block automatic reading. You can still use this job offer by copying it.",
  "offers.blocked.stepOpen": "Open the job offer in your browser.",
  "offers.blocked.stepCopy":
    "Press and hold the text, tap “Select all”, then “Copy”.",
  "offers.blocked.stepPaste": "Come back here and tap “Paste the job offer”.",
  "offers.blocked.open": "Open the job offer",
  "offers.blocked.paste": "Paste the job offer",
  "offers.blocked.empty":
    "Nothing is copied yet. Open the job offer, copy its text, then come back.",
  "offers.blocked.tooShort":
    "The copied text is too short. Copy the whole job offer, not just its link.",
  "offers.blocked.tooLong":
    "The copied text is too long. Copy only the job offer.",
  "offers.untitled": "Untitled job offer",

  "offers.sheet.title": "Job offer details",
  "offers.sheet.edit": "Correct",
  "offers.sheet.editTitle": "Correct the details",
  "offers.sheet.editBody":
    "Free. Your corrections are used for your score and your tailored CV.",
  "offers.sheet.save": "Save the details",
  "offers.sheet.onePerLine": "One per line.",
  "offers.sheet.deadlinePassed": "The deadline for this job offer has passed.",
  "offers.sheet.fields.title": "Position",
  "offers.sheet.fields.company": "Company",
  "offers.sheet.fields.location": "Location",
  "offers.sheet.fields.contractType": "Contract",
  "offers.sheet.fields.missions": "Duties",
  "offers.sheet.fields.skills": "Required skills",
  "offers.sheet.fields.education": "Degree",
  "offers.sheet.fields.experience": "Experience",
  "offers.sheet.fields.language": "CV language",
  "offers.sheet.fields.deadline": "Deadline",
  "offers.sheet.contract.none": "Not stated",
  "offers.sheet.contract.cdi": "Permanent",
  "offers.sheet.contract.cdd": "Fixed-term",
  "offers.sheet.contract.internship": "Internship",
  "offers.sheet.contract.freelance": "Freelance",
  "offers.sheet.contract.temporary": "Temporary",
  "offers.sheet.contract.other": "Other",
  "offers.sheet.language.fr": "French",
  "offers.sheet.language.en": "English",

  "offers.match.title": "Match with your CV",
  "offers.match.score": "{score} / 100",
  "offers.match.level.high": "Your CV already fits this job offer well.",
  "offers.match.level.medium":
    "Your CV partly fits this job offer: the tailored CV will highlight what matters.",
  "offers.match.level.low":
    "Your CV fits this job offer poorly for now: check the details and your global CV.",
  "offers.match.present": "In your CV",
  "offers.match.missing": "Missing from your CV",
  "offers.match.missingHint":
    "If you have this skill, add it to your global CV: the score updates.",
  "offers.match.noGlobalCv":
    "Create your global CV to see your score for this job offer.",
  "offers.match.createGlobalCv": "Create my global CV",

  "offers.tailor.cta": "Create my CV",

  "offers.errors.JOB_OFFER_NOT_FOUND":
    "This job offer does not exist or is no longer available. Add it again.",
  "offers.errors.JOB_OFFER_TEXT_TOO_SHORT":
    "This text is too short to be a job offer: paste the whole ad.",
  "offers.errors.JOB_OFFER_TEXT_TOO_LONG":
    "This text is too long: keep only the ad.",
  "offers.errors.JOB_OFFER_IMAGE_NOT_SUPPORTED":
    "This image cannot be read. Send a JPG, PNG or WEBP screenshot of 10 MB or less.",
  "offers.errors.JOB_OFFER_DAILY_LIMIT":
    "You added 20 job offers today. Come back tomorrow to add more.",
  "offers.errors.NOT_A_JOB_OFFER":
    "This does not look like a job offer. Check that you copied the right ad.",
  "offers.errors.JOB_OFFER_SHEET_INVALID":
    "A field is too long. Shorten it, then save.",
  "offers.errors.JOB_OFFER_NOT_READY":
    "The job offer is still being read. Wait a few seconds.",
  "offers.errors.JOB_OFFER_LINK_INVALID":
    "This link is not a public web page. Send a screenshot or paste the text.",
  "offers.errors.JOB_OFFER_LINK_UNREADABLE":
    "We could not read this page. Send a screenshot or paste the text.",
  "offers.errors.CONCURRENCY_CONFLICT":
    "The details changed in the meantime. Close, reopen the correction, then try again.",
  "offers.errors.AI_UNAVAILABLE":
    "Reading job offers is unavailable right now. Try again in a few minutes.",
  "offers.errors.AI_OUTPUT_REJECTED":
    "Reading did not give reliable details. Try with the job offer text.",
  "offers.errors.AI_FAILED":
    "Reading failed. Try with a screenshot or the job offer text.",
  "offers.errors.TOO_MANY_REQUESTS":
    "Too many job offers sent in a short time. Wait a moment, then try again.",
  "offers.tailor.ctaWithLetter": "Create the CV and letter",
};
