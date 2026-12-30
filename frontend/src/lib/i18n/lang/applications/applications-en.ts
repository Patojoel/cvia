import type { applicationsFrLang } from "./applications-fr";

export const applicationsEnLang: Record<
  keyof typeof applicationsFrLang,
  string
> = {
  "applications.untitled": "Untitled job",
  "applications.sentToday": "sent today",
  "applications.sentYesterday": "sent yesterday",
  "applications.sentOn": "sent on {date}",
  "applications.stage.sent": "Sent",
  "applications.stage.interview": "Interview",
  "applications.stage.refused": "Declined",
  "applications.stage.accepted": "Accepted",
  "applications.stageStep": "Step {step} of {total}: {stage}",
  "applications.channel.email": "Email",
  "applications.channel.whatsapp": "WhatsApp",
  "applications.channel.site": "Their site",

  "applications.list.interviewAt": "Interview at {time}",
  "applications.list.deadlineToday": "Last day to apply",
  "applications.list.deadlineSoon":
    "{days, plural, one {Only # day left to apply} other {Only # days left to apply}}",
  "applications.list.deadlinePassed": "Deadline passed",
  "applications.list.deadlineOn": "Before {date}",
  "applications.list.followUp": "Follow up",

  "applications.link.apply": "Apply",
  "applications.link.applyTitle": "Apply for this job",
  "applications.link.applyHint": "With a tailored CV, or your main CV",
  "applications.link.see": "See my application",
  "applications.link.seeHint": "You have already applied for this job",

  "applications.choice.title": "Which CV to send?",
  "applications.choice.papers": "Your CVs for this offer",
  "applications.choice.adapted": "CV tailored to the offer",
  "applications.choice.adaptedNew": "Your words, in the order that counts",
  "applications.choice.adaptedReady": "Ready since {date}",
  "applications.choice.generating": "Being prepared, a few more seconds",
  "applications.choice.global": "My main CV",
  "applications.choice.globalHint": "As it is, right now",
  "applications.choice.free": "Free",
  "applications.choice.outOf": "out of 100",
  "applications.choice.continue": "Continue with this CV",
  "applications.choice.adapt": "Tailor my CV",
  "applications.choice.follow": "See how it goes",
  "applications.choice.notEnough":
    "You have {balance, plural, one {# credit} other {# credits}} left, you need {cost}.",
  "applications.choice.noCv":
    "You need a CV first. It is free, and we come back to this offer.",
  "applications.choice.createCv": "Create my CV",

  "applications.compose.followUpTitle": "Read your follow-up",
  "applications.compose.by": "Send by",
  "applications.compose.to": "To",
  "applications.compose.toPhone": "WhatsApp number",
  "applications.compose.toPhoneHint":
    "With the country code, for example +237. Empty: you choose the contact in WhatsApp.",
  "applications.compose.emailMissing":
    "The offer gives no address. Write the employer's one.",
  "applications.compose.invalidEmail":
    "One address only, like jobs@company.cm.",
  "applications.compose.invalidPhone":
    "Write the number with its country code, like +237 6 99 00 00 00.",
  "applications.compose.subject": "Subject",
  "applications.compose.message": "Message",
  "applications.compose.adaptedCv": "Tailored CV",
  "applications.compose.globalCv": "Main CV",
  "applications.compose.letter": "Letter",
  "applications.compose.consent":
    "Nothing leaves from here: you are the one who sends it.",
  "applications.compose.openEmail": "Open my email",
  "applications.compose.openOffer": "See the job ad",
  "applications.compose.openGmail": "Nothing opened? Write it in Gmail",
  "applications.compose.preparedEmail":
    "{files, plural, one {Your CV is downloaded: attach it to the email.} other {Your CV and your letter are downloaded: attach them to the email.}} Once the email is sent, come back and tap “I sent it”.",
  "applications.compose.preparedWhatsApp":
    "{files, plural, one {Your CV is downloaded: attach it to the chat.} other {Your CV and your letter are downloaded: attach them to the chat.}} Then come back and tap “I sent it”.",
  "applications.compose.openWhatsApp": "Open WhatsApp",
  "applications.compose.markSent": "I sent it",
  "applications.compose.shared":
    "Once the message is gone, tap “I sent it” to follow this application.",
  "applications.compose.fileFailed":
    "Your CV could not be prepared. Check your connection, then try again.",

  "applications.sent.title": "It's on its way, {name}.",
  "applications.sent.titleNoName": "It's on its way.",
  "applications.sent.followUpTitle": "Follow-up sent.",
  "applications.sent.date": "Sent",
  "applications.sent.by": "By",
  "applications.sent.followUp":
    "Without an answer, we prepare a follow-up for you.",
  "applications.sent.seeAll": "See my jobs",
  "applications.sent.next": "Next offer",

  "applications.detail.where": "Where do you stand?",
  "applications.detail.waiting": "Waiting",
  "applications.detail.interview": "Interview",
  "applications.detail.refused": "Declined",
  "applications.detail.accepted": "Accepted",
  "applications.detail.hint.sent":
    "Note the employer's answer here as soon as it comes.",
  "applications.detail.hint.interview":
    "Read the offer and your CV again before you go.",
  "applications.detail.hint.refused":
    "Not this time. Your CV stays ready for the next offer.",
  "applications.detail.hint.accepted": "Congratulations on the job.",
  "applications.detail.changeDate": "Change the date",
  "applications.detail.followUpDue": "Time to follow up",
  "applications.detail.followUpText":
    "A short reminder, with your CV. We wrote it, you read it.",
  "applications.detail.note": "My note",
  "applications.detail.notePlaceholder":
    "A name, a number, what they told you on the phone",
  "applications.detail.noteHint": "Only you can see it.",
  "applications.detail.saveNote": "Save",
  "applications.detail.messages": "What you sent",
  "applications.detail.first": "Application",
  "applications.detail.followUpNumber": "Follow-up {number}",
  "applications.detail.noRecipient": "Contact chosen in WhatsApp",
  "applications.detail.offer": "The offer",
  "applications.detail.cv": "My CV",
  "applications.detail.delete": "Remove from my list",
  "applications.detail.deleteTitle": "Remove this application?",
  "applications.detail.deleteText":
    "Its progress, your note and your messages are erased here. An email already sent stays with the employer.",
  "applications.detail.deleteConfirm": "Remove",
  "applications.detail.deleteCancel": "Keep",
  "applications.interview.title": "When is the interview?",
  "applications.interview.text": "The date shows in My jobs.",
  "applications.interview.day": "Day",
  "applications.interview.time": "Time",
  "applications.interview.save": "Save the interview",

  "applications.home.interview":
    "{count, plural, one {# interview} other {# interviews}}",
  "applications.home.followUp":
    "{count, plural, one {# to follow up} other {# to follow up}}",
  "applications.home.toSend":
    "{count, plural, one {# to send} other {# to send}}",
  "applications.home.sent": "{count, plural, =0 {None sent} other {# sent}}",

  "applications.errors.APPLICATION_NOT_FOUND":
    "This application no longer exists. Go back to the list.",
  "applications.errors.APPLICATION_ALREADY_EXISTS":
    "You have already applied for this job. Open it in My jobs to follow up.",
  "applications.errors.APPLICATION_RECIPIENT_INVALID":
    "This recipient is not valid. Correct it, then try again.",
  "applications.errors.APPLICATION_MESSAGE_INVALID":
    "The message is empty or too long (4,000 characters at most).",
  "applications.errors.APPLICATION_CLOSED":
    "The employer has already answered: there is nothing left to follow up.",
  "applications.errors.FOLLOW_UP_TOO_SOON":
    "Your last message is less than 24 hours old. Give them time to answer.",
  "applications.errors.FOLLOW_UP_LIMIT":
    "You have already followed up 3 times. Better move on to another offer.",
  "applications.errors.APPLICATION_STEP_INVALID":
    "Check the interview date: it must be within a year.",
  "applications.errors.APPLICATION_NOTE_TOO_LONG":
    "The note is too long: 2,000 characters at most.",
  "applications.errors.TAILORED_CV_NOT_FOUND":
    "This tailored CV no longer exists. Choose another one.",
  "applications.errors.GLOBAL_CV_NOT_FOUND":
    "You do not have a CV yet. Create it for free, then come back to this offer.",
  "applications.errors.CONCURRENCY_CONFLICT":
    "This application changed on another device. Read it again, then try again.",
  "applications.errors.TOO_MANY_REQUESTS":
    "Too many sends in a short time. Try again in an hour.",
  "applications.compose.copy": "Copy the message",
  "applications.compose.copied": "Message copied",
  "applications.compose.copyRefused":
    "Copying did not work. Select the text by hand.",
  "applications.written.title": "Write a tailored message",
  "applications.written.action": "Write my message",
  "applications.written.refund": "Your credit is returned if writing fails.",
  "applications.written.notEnough": "You need 1 credit to write a message.",
  "applications.written.willReplace": "Your current message will be replaced.",
  "applications.written.ready": "Your new message is ready. Read it over.",
  "applications.written.failed":
    "The message could not be written. Your credit is returned: you can try again.",
  "applications.written.unreadable":
    "Your message cannot be shown. Check your connection.",
  "applications.errors.WRITTEN_MESSAGE_NOT_FOUND":
    "This message no longer exists. Ask for a new one.",
  "applications.errors.INSUFFICIENT_CREDITS":
    "Your balance is too low. Top up your credits, then try again.",
  "applications.errors.AI_TOO_MANY_REJECTIONS":
    "Too many requests were rejected today. No credit was taken. Try again tomorrow.",
  "applications.apply.steps": "Steps to apply",
  "applications.apply.step.cv": "CV",
  "applications.apply.step.letter": "Letter",
  "applications.apply.step.message": "Message",
  "applications.apply.step.send": "Send",
  "applications.apply.back": "Back",
  "applications.apply.cv.title": "Read your CV",
  "applications.apply.cv.tailored": "It is already tailored to this offer.",
  "applications.apply.cv.global": "This is your main CV, as it is.",
  "applications.apply.cv.preview": "Your CV",
  "applications.apply.cv.confirm": "My CV is good",
  "applications.apply.cv.correct": "Fix my CV",
  "applications.apply.letter.title": "Read your letter",
  "applications.apply.letter.hint": "It is about this offer and about you.",
  "applications.apply.letter.confirm": "My letter is good",
  "applications.apply.letter.correct": "Fix it",
  "applications.apply.letter.skip": "Do not attach it",
  "applications.apply.letter.noneTitle": "Your letter",
  "applications.apply.letter.none": "You do not have to send one.",
  "applications.apply.letter.writeHint":
    "A letter says why this job suits you. Once it is written, tap Resume my application.",
  "applications.apply.letter.globalCv":
    "To get a letter, first tailor your CV to this offer.",
  "applications.apply.letter.failed":
    "The letter could not be written. Your credits are back.",
  "applications.apply.letter.write": "Write my letter",
  "applications.apply.letter.without": "Continue without a letter",
  "applications.apply.message.title": "Here is what to write",
  "applications.apply.message.hint": "The message is ready. Read it.",
  "applications.apply.message.by.email": "By email",
  "applications.apply.message.by.whatsapp": "By WhatsApp",
  "applications.apply.message.noPhone":
    "You will choose the contact in WhatsApp.",
  "applications.apply.message.confirm": "My message is good",
  "applications.apply.message.correct": "Fix the message",
  "applications.apply.message.incomplete": "Complete the message to continue.",
  "applications.apply.send.title": "All is ready",
  "applications.apply.send.hint": "Do these 3 things, in this order.",
  "applications.apply.send.recipient": "Recipient: {recipient}",
  "applications.apply.send.contactLater":
    "You will choose the contact in WhatsApp.",
  "applications.apply.send.done": "Done",
  "applications.apply.send.download.title": "Download your files",
  "applications.apply.send.download.action": "Download",
  "applications.apply.send.download.again": "Download again",
  "applications.apply.send.open.email": "Open your email",
  "applications.apply.send.open.whatsapp": "Open WhatsApp",
  "applications.apply.send.open.hint": "Your message is already written there.",
  "applications.apply.send.open.action": "Open",
  "applications.apply.send.open.again": "Open again",
  "applications.apply.send.open.gmail": "Open in Gmail",
  "applications.apply.send.join.title": "Attach the files, then send",
  "applications.apply.send.join.email":
    "Tap the paperclip, then choose your files.",
  "applications.apply.send.join.whatsapp":
    "Tap the paperclip, then Document, and choose your files.",
  "applications.apply.send.join.shared":
    "Your files are already attached. Choose the contact, then send.",
  "applications.apply.resume": "Resume my application",
  "myOffers.newSearch": "New search",
  "myOffers.filters.step": "Steps",
  "myOffers.step.all": "All {count}",
  "myOffers.step.new": "New {count}",
  "myOffers.step.to_send": "To send {count}",
  "myOffers.step.sent": "Sent {count}",
  "myOffers.step.answered": "Replies {count}",
  "myOffers.count": "{count, plural, =0 {No job} one {# job} other {# jobs}}",
  "myOffers.filters.open": "Filter",
  "myOffers.filters.openActive": "Filter ({count})",
  "myOffers.filters.clear": "Clear all",
  "myOffers.filters.title": "Filter my jobs",
  "myOffers.filters.hint": "The list changes as you choose.",
  "myOffers.filters.country": "Country",
  "myOffers.filters.anyCountry": "All countries",
  "myOffers.filters.city": "City",
  "myOffers.filters.cityPlaceholder": "Type a city",
  "myOffers.filters.period": "Jobs posted",
  "myOffers.filters.undated": "Ads without a date are hidden.",
  "myOffers.filters.remote": "Remote only",
  "myOffers.filters.show":
    "{count, plural, =0 {No job to show} one {Show # job} other {Show # jobs}}",
  "myOffers.period.any": "All",
  "myOffers.period.today": "Today",
  "myOffers.period.week": "7 days",
  "myOffers.period.month": "30 days",
  "myOffers.period.custom": "Exact dates",
  "myOffers.column.offer": "Job",
  "myOffers.column.published": "Posted",
  "myOffers.column.state": "Where I am",
  "myOffers.remote": "Remote",
  "myOffers.undated": "Not given",
  "myOffers.state.undated": "No date given",
  "myOffers.state.published": "Posted {when}",
  "myOffers.state.publishedOn": "Posted on {date}",
  "myOffers.state.new": "New job",
  "myOffers.state.cvReady": "CV ready",
  "myOffers.state.sent":
    "{days, plural, =0 {Sent today} one {Sent yesterday} other {Sent # days ago}}",
  "myOffers.state.noAnswer":
    "{days, plural, =0 {Sent, no answer} one {Sent yesterday, no answer} other {Sent, # days without answer}}",
  "myOffers.state.interview": "Interview coming",
  "myOffers.state.interviewOn": "Interview on {date}",
  "myOffers.state.refused": "Declined",
  "myOffers.state.accepted": "Accepted",
  "myOffers.action.apply": "Apply",
  "myOffers.action.send": "Send",
  "myOffers.action.followUp": "Follow up",
  "myOffers.action.see": "View",
  "myOffers.action.prepare": "Prepare",
  "myOffers.detail.label": "Job details",
  "myOffers.detail.whatLeaves": "What will be sent",
  "myOffers.detail.cv": "My CV, tailored to this job",
  "myOffers.detail.cvReady": "My tailored CV",
  "myOffers.detail.letter": "My letter, if you want one",
  "myOffers.detail.seeOffer": "Read the job",
  "myOffers.remove.action": "Remove from my jobs",
  "myOffers.remove.title": "Remove this job?",
  "myOffers.remove.text":
    "It will not come back to the list. Your tailored CV and your application are not deleted.",
  "myOffers.remove.confirm": "Remove",
  "myOffers.remove.cancel": "Keep",
  "myOffers.empty.title": "No job yet",
  "myOffers.empty.text":
    "Search for jobs: they show up here, with what is left to do for each one.",
  "myOffers.empty.search": "Search for jobs",
  "myOffers.empty.add": "I already have a job ad",
  "myOffers.filtered.title": "No job matches these filters",
  "myOffers.filtered.text": "Your jobs are still here.",
  "applications.errors.JOB_OFFER_NOT_FOUND":
    "This job is no longer in your list.",
};
