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

  "applications.list.sentThisMonth": "sent this month",
  "applications.list.interviews":
    "{count, plural, one {# interview landed} other {# interviews landed}}",
  "applications.list.interviewAt": "Interview at {time}",
  "applications.list.toSend": "To send",
  "applications.list.sent": "Sent",
  "applications.list.cvReady": "Tailored CV ready",
  "applications.list.deadlineToday": "Last day to apply",
  "applications.list.deadlineSoon":
    "{days, plural, one {Only # day left to apply} other {Only # days left to apply}}",
  "applications.list.deadlinePassed": "Deadline passed",
  "applications.list.deadlineOn": "Before {date}",
  "applications.list.send": "Send",
  "applications.list.followUp": "Follow up",
  "applications.list.noAnswer":
    "{days, plural, one {No answer for # day} other {No answer for # days}}",
  "applications.list.emptyTitle": "No application sent yet",
  "applications.list.emptyText":
    "Add a job offer: you apply from here and follow the answers in the same place.",
  "applications.list.emptyAction": "Add an offer",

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
  "applications.choice.topUp": "Top up my credits",
  "applications.choice.notEnough":
    "You have {balance, plural, one {# credit} other {# credits}} left, you need {cost}.",
  "applications.choice.noCv":
    "You need a CV first. It is free, and we come back to this offer.",
  "applications.choice.createCv": "Create my CV",

  "applications.compose.title": "Read it, then send it",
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
  "applications.compose.openOffer": "Look in the job ad",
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
  "applications.sent.seeAll": "See my applications",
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
  "applications.detail.noteSaved": "Note saved",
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
  "applications.interview.text":
    "The date stays at the top of your applications until that day.",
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
    "You have already applied for this job. Open it in your applications to follow up.",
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
};
