import type { cvsFrLang } from "./cvs-fr";

export const cvsEnLang: Record<keyof typeof cvsFrLang, string> = {
  "cvs.balance": "Balance: {count, plural, one {# credit} other {# credits}}",
  "cvs.balanceAfter":
    "After: {count, plural, one {# credit} other {# credits}}",
  "cvs.chooser.resume": "Continue my CV",
  "cvs.chooser.guidedBody":
    "5 small steps. You tap answers, with hardly any writing.",
  "cvs.chooser.importBody":
    "A photo of the paper, PDF or Word: we read it for you.",
  "cvs.chooser.reassurance":
    "Your answers are kept: you can stop and come back later.",
  "cvs.sections.identity": "Identity and links",
  "cvs.sections.summary": "Summary",
  "cvs.sections.experiences": "Experience",
  "cvs.sections.educations": "Education",
  "cvs.sections.skills": "Skills",
  "cvs.sections.languages": "Languages",
  "cvs.sections.projects": "Projects",
  "cvs.sections.volunteering": "Volunteering",
  "cvs.sections.interests": "Interests",
  "cvs.sections.extras": "Additional details",
  "cvs.extras.hint":
    "Optional. These details only appear on the formats where it is customary: personal details in French-speaking Africa, referees in English-speaking Africa.",
  "cvs.links.title": "Links",
  "cvs.links.hint":
    "LinkedIn, GitHub, GitLab, your website... Paste the address of your page. Your portfolio uses them too.",
  "cvs.links.linkN": "Address of link {n}",
  "cvs.links.add": "Add a link",
  "cvs.links.remove": "Remove link {n}",
  "cvs.links.max": "You have your {count} links. Remove one to add another.",
  "cvs.links.onCv": "Show on my CVs",
  "cvs.links.invalid":
    "This address is not complete. Example: linkedin.com/in/your-name",
  "cvs.links.duplicate": "This link is already in the list.",
  "cvs.links.toFix":
    'A link needs fixing in "Identity and links". Correct it or remove it, then save.',
  "cvs.links.asked":
    "{count, plural, one {The job offer asks for this link} other {The job offer asks for these links}}",
  "cvs.links.askedHint":
    "{count, plural, one {Your CV does not have it yet. Adding it is free.} other {Your CV does not have them yet. Adding them is free.}}",
  "cvs.links.addAsked": "Add to this CV",
  "cvs.links.site.linkedin": "LinkedIn",
  "cvs.links.site.github": "GitHub",
  "cvs.links.site.gitlab": "GitLab",
  "cvs.links.site.behance": "Behance",
  "cvs.links.site.dribbble": "Dribbble",
  "cvs.links.site.youtube": "YouTube",
  "cvs.links.site.instagram": "Instagram",
  "cvs.links.site.facebook": "Facebook",
  "cvs.links.site.x": "X",
  "cvs.links.site.tiktok": "TikTok",
  "cvs.links.site.website": "Website",
  "cvs.links.site.portfolio": "Your portfolio",
  "cvs.editor.optional": "Optional",
  "cvs.editor.addReferee": "Add a referee",
  "cvs.editor.refereeN": "Referee {n}",
  "cvs.fields.birthDate": "Date of birth",
  "cvs.fields.birthDateHint": "As year-month-day, for example 1998-04-12.",
  "cvs.fields.nationality": "Nationality",
  "cvs.fields.maritalStatus": "Marital status",
  "cvs.fields.referee.name": "Name",
  "cvs.fields.referee.role": "Position",
  "cvs.fields.referee.organization": "Company or school",
  "cvs.fields.referee.contact": "Contact",
  "cvs.fields.referee.contactHint": "Phone or email, with their consent.",
  "cvs.fields.fullName": "Full name",
  "cvs.fields.headline": "Target job",
  "cvs.fields.city": "City",
  "cvs.fields.phone": "Phone",
  "cvs.fields.email": "Email",
  "cvs.fields.summary": "Summary",
  "cvs.fields.summaryHint":
    "3 to 4 lines: who you are, what you can do, what you are looking for.",
  "cvs.fields.experience.title": "Job title",
  "cvs.fields.experience.company": "Employer",
  "cvs.fields.experience.city": "City",
  "cvs.fields.experience.start": "Start",
  "cvs.fields.experience.end": "End",
  "cvs.fields.experience.periodHint":
    "Year or year-month (2022 or 2022-01). Leave the end empty if you still work there.",
  "cvs.fields.experience.missions": "What did you do in this job?",
  "cvs.fields.experience.missionsHint":
    "One task per line. A figure helps: number of clients, amount, deadline.",
  "cvs.fields.education.degree": "Degree",
  "cvs.fields.education.school": "School or university",
  "cvs.fields.education.city": "City",
  "cvs.fields.education.year": "Year",
  "cvs.fields.skill": "Skill",
  "cvs.fields.skillPlaceholder": "E.g. Excel, Sage, driving licence",
  "cvs.fields.interest": "Interest",
  "cvs.fields.interestPlaceholder": "E.g. football, reading",
  "cvs.fields.language.name": "Language",
  "cvs.fields.language.level": "Level",
  "cvs.fields.language.levelHint": "E.g. native, fluent, intermediate, basic.",
  "cvs.fields.project.name": "Project",
  "cvs.fields.project.description": "Description",
  "cvs.fields.volunteering.role": "Role",
  "cvs.fields.volunteering.organization": "Organisation",
  "cvs.fields.volunteering.description": "What you do there",
  "cvs.editor.remove": "Remove",
  "cvs.editor.add": "Add",
  "cvs.editor.removeTag": "Remove {tag}",
  "cvs.editor.addExperience": "Add a job",
  "cvs.editor.experienceN": "Job {n}",
  "cvs.editor.addEducation": "Add a degree",
  "cvs.editor.educationN": "Degree {n}",
  "cvs.editor.addLanguage": "Add a language",
  "cvs.editor.languageN": "Language {n}",
  "cvs.editor.addProject": "Add a project",
  "cvs.editor.projectN": "Project {n}",
  "cvs.editor.addVolunteering": "Add a commitment",
  "cvs.editor.volunteeringN": "Commitment {n}",
  "cvs.editor.toCheck": "To check",
  "cvs.editor.toComplete": "To complete",
  "cvs.editor.filled": "Filled",
  "cvs.voice.start": "Answer by voice",
  "cvs.voice.recording": "Recording · 2 minutes at most",
  "cvs.voice.afterStop":
    "After you stop, your voice becomes text. You read and correct it before confirming.",
  "cvs.voice.stop": "Stop recording",
  "cvs.voice.cancel": "Cancel and type",
  "cvs.voice.transcribing": "Transcribing…",
  "cvs.voice.denied":
    "The microphone is not allowed. Allow it in your browser, or type your answer.",
  "cvs.rewrite.ask": "Improve wording",
  "cvs.rewrite.title": "Suggested rewording",
  "cvs.rewrite.noInvention":
    "Nothing is added: these are your details, better written.",
  "cvs.rewrite.accept": "Accept the suggestion",
  "cvs.rewrite.edit": "Edit",
  "cvs.rewrite.keepMine": "Keep mine",
  "cvs.global.title": "My global CV",
  "cvs.global.scoreFree": "Free · recalculated after each change",
  "cvs.global.reload": "Load the latest version",
  "cvs.global.saving": "Saving…",
  "cvs.global.saved": "Saved automatically",
  "cvs.global.tailor": "Tailor my CV to an offer",
  "cvs.tailored.emptyTitle": "No tailored CV yet",
  "cvs.tailored.emptyText":
    "Add a job offer: your main CV is tailored to it. Each tailored CV shows up here as a card.",
  "cvs.tailored.newOffer": "New offer",
  "cvs.tailored.needGlobalTitle": "Start with your main CV",
  "cvs.tailored.needGlobalText":
    "Every CV tailored to an offer starts from your main CV.",
  "cvs.tailored.createGlobal": "Create my main CV",
  "cvs.tailor.title": "Your CV tailored to this offer",
  "cvs.tailor.text":
    "Your main CV is rewritten for this offer: nothing is made up, only the order and the wording change. About 30 seconds.",
  "cvs.tailor.language": "CV language",
  "cvs.tailor.language.fr": "French",
  "cvs.tailor.language.en": "English",
  "cvs.tailor.already":
    "You already have a CV for this offer. A new one will be created next to it, and paid for.",
  "cvs.tailor.balance":
    "Balance: {balance, plural, one {# credit} other {# credits}}. Refunded if the generation fails.",
  "cvs.tailor.notEnough":
    "Balance: {balance, plural, one {# credit} other {# credits}}. This CV needs {cost}.",
  "cvs.retry.notEnough":
    "Balance: {balance, plural, one {# credit} other {# credits}}. You need {cost} to try again.",
  "cvs.tailored.generating.title": "Your CV is being prepared",
  "cvs.tailored.generating.text":
    "Less than 30 seconds. You can leave this screen: the CV will wait for you in My CVs.",
  "cvs.tailored.failed.title": "The CV could not be prepared",
  "cvs.tailored.failed.refund": "Your credits have been refunded.",
  "cvs.tailored.failed.back": "Back to the offer",
  "cvs.tailored.createdOn": "Created on {date}",
  "cvs.tailored.previewLabel": "Tailored CV preview",
  "cvs.tailored.download": "File",
  "cvs.tailored.downloadPdf": "PDF, to send",
  "cvs.tailored.downloadWord": "Word, to edit",
  "cvs.tailored.rename": "Rename",
  "cvs.tailored.duplicate": "Duplicate",
  "cvs.tailored.delete": "Delete",
  "cvs.tailored.renameTitle": "Rename this CV",
  "cvs.tailored.renameText":
    "The name helps you find it in My CVs. It does not appear on the CV.",
  "cvs.tailored.titleLabel": "CV name",
  "cvs.tailored.titleHint": "1 to {max} characters.",
  "cvs.tailored.renameConfirm": "Save the name",
  "cvs.tailored.deleteTitle": "Delete this tailored CV?",
  "cvs.tailored.deleteText":
    "It disappears from My CVs. Credits spent are not refunded; your main CV does not change.",
  "cvs.tailored.deleteConfirm": "Delete for good",
  "cvs.tailored.deleteCancel": "Keep this CV",
  "cvs.tailored.card.generating": "Less than 30 seconds",
  "cvs.tailored.card.ready": "Created on {date}",
  "cvs.tailored.card.failed": "Credits returned",
  "cvs.errors.TAILORED_CV_NOT_FOUND":
    "This tailored CV no longer exists. Find your CVs in My CVs.",
  "cvs.errors.TAILORED_CV_COPIES_LIMIT":
    "You already have 200 tailored CVs. Delete the ones you no longer need, then try again.",
  "cvs.errors.TAILORED_CV_NOT_READY":
    "This CV is still being prepared. Wait for it to finish, then try again.",
  "cvs.errors.TAILORED_CV_TITLE_INVALID":
    "The name must be 1 to 60 characters.",
  "cvs.errors.TAILORED_CV_LANGUAGE_INVALID": "Choose French or English.",
  "cvs.errors.JOB_OFFER_NOT_READY":
    "The offer is still being read. Wait for its sheet, then try again.",
  "cvs.errors.JOB_OFFER_NOT_FOUND":
    "This offer no longer exists. Add it again.",
  "cvs.edit.title": "Edit my CV",
  "cvs.edit.tabEdit": "Edit",
  "cvs.edit.tabPreview": "Preview",
  "cvs.edit.previewLabel": "CV preview while typing",
  "cvs.edit.previewNote":
    "Instant preview. The downloaded PDF is the reference.",
  "cvs.edit.save": "Save",
  "cvs.edit.unsaved": "Not saved",
  "cvs.edit.upToDate": "Saved",
  "cvs.edit.restored": "Your unsaved changes were restored.",
  "cvs.edit.leaveTitle": "Save your changes?",
  "cvs.edit.leaveText": "You changed your CV without saving it.",
  "cvs.edit.leaveDiscard": "Leave without saving",
  "cvs.overview.savedOn": "Saved on {date}",
  "cvs.overview.delete": "Delete the CV",
  "cvs.overview.openLayout": "Layout and download",
  "cvs.overview.previewLabel": "Preview of your CV",
  "cvs.overview.deleteTitle": "Delete your main CV?",
  "cvs.overview.deleteText":
    "The CV, its photo and its layout will be erased. Credits already spent are not refunded.",
  "cvs.overview.deleteHint":
    "Your name, your job and your contact details stay, for your next CV. Creating a new one is free.",
  "cvs.overview.deleteConfirm": "Delete my CV",
  "cvs.overview.deleteCancel": "Cancel",
  "cvs.import.notEnough":
    "You need {cost} credits and you have {balance} left. Creating your CV by answering questions is free.",
  "cvs.import.title": "Show us your CV",
  "cvs.import.body":
    "Even creased or handwritten. You check everything afterwards.",
  "cvs.import.choose": "Choose a file",
  "cvs.import.takePhoto": "Take a photo",
  "cvs.import.fileHint": "PDF or Word, 10 MB at most",
  "cvs.import.photoHint": "The paper flat, in good light",
  "cvs.import.problems.tooLarge": "File too large: 10 MB at most.",
  "cvs.import.problems.empty": "This file is empty.",
  "cvs.import.ready": "{size} KB · ready to import",
  "cvs.import.refund": "Refunded if the reading fails.",
  "cvs.import.gift.title": "Paid with your free credits",
  "cvs.import.gift.body":
    "{cost} used, {left} left after that. Refunded if the reading fails.",
  "cvs.import.missing": "Take a photo or choose a file.",
  "cvs.import.start": "Read my CV",
  "cvs.job.readingTitle": "We are reading your CV",
  "cvs.job.composingTitle": "Creating your CV…",
  "cvs.job.retouchingTitle": "Retouching your photo…",
  "cvs.job.wait":
    "About 20 seconds. You can leave this screen: the work goes on.",
  "cvs.job.failedTitle": "It did not work",
  "cvs.job.refunded": "Your credits have been refunded.",
  "cvs.job.back": "Back to My CVs",
  "cvs.errors.GLOBAL_CV_EXISTS":
    "You already have a global CV. Open it in My CVs to edit it.",
  "cvs.errors.GLOBAL_CV_NOT_FOUND":
    "You don't have a global CV yet. Create it from My CVs.",
  "cvs.errors.CV_DOCUMENT_INVALID":
    "A field is too long or a date is badly written (2022 or 2022-01). Fix it and try again.",
  "cvs.errors.CV_DRAFT_INCOMPLETE":
    "Enter at least your name before creating your CV.",
  "cvs.errors.CV_FILE_NOT_SUPPORTED":
    "This file could not be read. Choose a PDF, a Word file (.docx) or a sharp photo of 10 MB at most.",
  "cvs.errors.CV_IMPORT_NOT_FOUND":
    "This import cannot be found. Start again from My CVs.",
  "cvs.errors.AUDIO_NOT_SUPPORTED":
    "This recording could not be read. Try again, 2 minutes at most, or type your answer.",
  "cvs.errors.INSUFFICIENT_CREDITS":
    "Your balance is too low. Top up your credits: nothing is lost.",
  "cvs.errors.AI_UNAVAILABLE":
    "The assistant is temporarily unavailable. Try again in a moment.",
  "cvs.errors.AI_OUTPUT_REJECTED":
    "The assistant's answer was not usable. Try again.",
  "cvs.errors.AI_FAILED": "Processing failed. Try again in a moment.",
  "cvs.errors.PHOTO_CHANGED":
    "Your photo changed during the retouch. Your credits are refunded: start the retouch again on the new photo.",
  "cvs.errors.AI_JOB_UNREADABLE":
    "The file could not be read back. Start the import again.",
  "cvs.errors.AI_JOB_NOT_FOUND":
    "This task cannot be found. Go back to My CVs.",
  "cvs.errors.CONCURRENCY_CONFLICT":
    "Your CV was changed on another device. Load the latest version.",
  "cvs.errors.IDEMPOTENCY_KEY_REUSED":
    "This request was already used. Go back and start again.",
  "cvs.errors.TOO_MANY_REQUESTS": "Too many requests. Try again in an hour.",
  "cvs.improve.title": "Improve: {subject}",
  "cvs.improve.wholeCv": "the whole CV",
  "cvs.improve.text.configure":
    "The AI rewrites the text with your own information, without making anything up.",
  "cvs.improve.text.waiting": "This usually takes less than a minute.",
  "cvs.improve.text.failed": "Your credits have been returned.",
  "cvs.improve.text.result": "Compare, then keep the sections you like.",
  "cvs.improve.tone": "Tone",
  "cvs.improve.tones.none": "No preference",
  "cvs.improve.tones.shorter": "Shorter",
  "cvs.improve.tones.formal": "More formal",
  "cvs.improve.tones.impactful": "More impactful",
  "cvs.improve.instruction": "Instruction (optional)",
  "cvs.improve.instructionPlaceholder":
    "For example: highlight team management",
  "cvs.improve.promise":
    "Two proposals, the second one free. Your CV only changes if you tap Keep.",
  "cvs.improve.start": "Propose",
  "cvs.improve.notEnough":
    "You need {credits, plural, one {# credit} other {# credits}} to continue.",
  "cvs.improve.balance":
    "Balance: {balance, plural, one {# credit} other {# credits}}",
  "cvs.improve.waiting": "The AI is preparing two proposals…",
  "cvs.improve.before": "Before",
  "cvs.improve.after": "After",
  "cvs.improve.keepSection": "Keep",
  "cvs.improve.keepNote":
    "What you keep is added to your changes. Remember to save.",
  "cvs.improve.keep": "Keep in my CV",
  "cvs.improve.other": "See the other proposal (free)",
  "cvs.improve.discard": "Keep nothing",
  "cvs.improve.fillFirst":
    "Fill in this section first to improve it with the AI.",
  "cvs.improve.sectionButton": "Improve with AI",
  "cvs.errors.CV_SECTION_NOT_IMPROVABLE":
    "This section cannot be improved by the AI. Edit it yourself.",
  "cvs.errors.CV_SECTION_EMPTY":
    "This section is empty. Fill it in, save, then try again.",
  "cvs.errors.CV_IMPROVEMENT_NOT_FOUND":
    "This proposal no longer exists. Start a new improvement.",
  "cvs.improve.sections.headline": "the headline",
  "cvs.improve.sections.summary": "the summary",
  "cvs.improve.sections.skills": "the skills",
  "cvs.improve.sections.projects": "the projects",
  "cvs.improve.sections.volunteering": "the volunteering",
  "cvs.improve.sections.interests": "the interests",
  "cvs.improve.rows.headline": "Headline",
  "cvs.improve.rows.summary": "Summary",
  "cvs.improve.rows.skills": "Skills",
  "cvs.improve.rows.projects": "Projects",
  "cvs.improve.rows.volunteering": "Volunteering",
  "cvs.improve.rows.interests": "Interests",
  "cvs.edit.intro":
    "Tap a section to edit it. The preview follows your typing; nothing changes before Save.",
  "cvs.improve.sectionHint":
    "The AI rewrites this text with your information. Nothing changes without your approval.",
  "cvs.errors.COVER_LETTER_NOT_FOUND":
    "This letter does not exist yet. Request it from your tailored CV.",
  "cvs.errors.COVER_LETTER_NOT_READY":
    "The letter is still being written. Wait for it to finish, then try again.",
  "cvs.errors.COVER_LETTER_TONE_INVALID":
    "This tone does not exist. Choose formal, administrative or modern.",
  "cvs.errors.COVER_LETTER_BODY_INVALID":
    "The letter must contain text, 5000 characters at most.",
  "cvs.errors.VERSION_NOT_FOUND":
    "This version is no longer available. Open the list of versions again.",
  "cvs.tailor.noGlobal":
    "You need a CV first. Create it in 5 small steps, for free: we then come back to this offer.",
  "cvs.tailor.guidedCta": "Create my CV, free",
  "cvs.tailor.withLetter": "With the cover letter",
  "cvs.tailor.withLetterHint":
    "+1 credit: the letter is written with the CV, in the same language.",
  "cvs.tailored.edit": "Edit",
  "cvs.tailored.letter": "Letter",
  "cvs.tailored.versions": "Versions",
  "cvs.edit.tailoredTitle": "Edit this tailored CV",
  "cvs.edit.tailoredIntro":
    "Your changes only affect this CV. Saving creates a new version.",
  "cvs.edit.tailoredNotReady":
    "This CV is not ready yet: you can edit it once it is generated.",
  "cvs.edit.tailoredBack": "Back to the tailored CV",
  "cvs.letter.title": "Cover letter",
  "cvs.letter.tone": "Tone",
  "cvs.letter.tone.formal": "Formal",
  "cvs.letter.tone.administrative": "Administrative",
  "cvs.letter.tone.modern": "Modern",
  "cvs.letter.toneHint.formal": "Classic and polite, for most companies.",
  "cvs.letter.toneHint.administrative":
    "Plain and by the rules, for a public exam or an administration.",
  "cvs.letter.toneHint.modern": "Direct and warm, for a start-up or an NGO.",
  "cvs.letter.write": "Write the letter",
  "cvs.letter.empty.title": "No letter yet",
  "cvs.letter.empty.text":
    "The letter uses the facts of this CV and the target offer, without inventing anything.",
  "cvs.letter.writing.title": "Writing the letter",
  "cvs.letter.writing.text":
    "A few seconds. You can leave this screen, the letter will wait for you.",
  "cvs.letter.failed.refund": "Your credits have been refunded.",
  "cvs.letter.failed.kept": "Your tailored CV is kept.",
  "cvs.letter.meta": "Tone: {tone}. Edited on {date}",
  "cvs.letter.editLabel": "Letter text",
  "cvs.letter.editHint":
    "{count} / {max} characters. Editing the letter is free.",
  "cvs.letter.editCancel": "Cancel",
  "cvs.letter.editSave": "Save",
  "cvs.letter.edit": "Edit",
  "cvs.letter.copy": "Copy",
  "cvs.letter.copied": "Letter copied",
  "cvs.letter.whatsapp": "WhatsApp",
  "cvs.letter.changeTone": "Tone",
  "cvs.letter.versions": "Versions",
  "cvs.letter.word": "Word",
  "cvs.letter.pdf": "Download as PDF",
  "cvs.letter.requestTitle": "Write the letter",
  "cvs.letter.requestText":
    "Choose the tone. The letter is written in the CV's language.",
  "cvs.letter.rewriteTitle": "Change tone",
  "cvs.letter.rewriteText":
    "A new letter replaces the current one, which stays in the versions.",
  "cvs.letter.fileSuffix": "Letter",
  "cvs.versions.letterTitle": "Letter versions",
  "cvs.versions.cvTitle": "CV versions",
  "cvs.versions.text":
    "The last 20 versions are kept. Going back to a version creates a new one.",
  "cvs.versions.reason.generated": "Generated",
  "cvs.versions.reason.copied": "Copied",
  "cvs.versions.reason.edited": "Edited",
  "cvs.versions.reason.restored": "Restored",
  "cvs.versions.reason.updated": "Updated from the global CV",
  "cvs.versions.current": "Current · {date}",
  "cvs.versions.restore": "Go back",
  "cvs.push.title": "Add to your global CV?",
  "cvs.push.text":
    "This CV has items your global CV does not. Tick the ones to add.",
  "cvs.push.section.experiences": "Experience",
  "cvs.push.section.educations": "Education",
  "cvs.push.section.skills": "Skill",
  "cvs.push.section.languages": "Language",
  "cvs.push.section.projects": "Project",
  "cvs.push.section.volunteering": "Volunteering",
  "cvs.push.section.interests": "Interest",
  "cvs.push.section.links": "Link",
  "cvs.push.confirm":
    "{count, plural, =0 {Tick an item} one {Add # item} other {Add # items}}",
  "cvs.push.skip": "Not now",
  "cvs.updates.title": "Update your tailored CVs?",
  "cvs.updates.text":
    "These tailored CVs do not have your latest changes yet. Free, no AI.",
  "cvs.updates.note":
    "Additions and changes are copied; what you deleted stays in the tailored CVs.",
  "cvs.updates.confirm":
    "{count, plural, =0 {Tick a CV} one {Update # CV} other {Update # CVs}}",
  "cvs.updates.skip": "Not now",
  "cvs.score": "{score} / 100",
  "cvs.overview.scoreLabel": "Score",
  "cvs.overview.content": "Content",
  "cvs.overview.nothingYet": "Nothing yet",
  "cvs.overview.add": "Add",
  "cvs.overview.tile.edit": "Edit",
  "cvs.overview.tile.layout": "Layout",
  "cvs.overview.tile.layoutHint": "Template, photo",
  "cvs.overview.tile.improve": "Improve",
  "cvs.overview.tile.improveEmpty": "Fill in first",
  "cvs.tailored.globalHint": "The base of all your CVs",
  "cvs.tailored.listTitle": "Tailored to a job offer",
  "cvs.tailored.badge.generating": "In progress",
  "cvs.tailored.badge.pending": "Score coming soon",
  "cvs.tailored.badge.failed": "Failed",
  "cvs.tailored.enlarge": "Enlarge the CV preview",
  "cvs.letter.seeCv": "See the CV",
  "cvs.translation.action.en": "Translate into English",
  "cvs.translation.action.fr": "Translate into French",
  "cvs.translation.hint":
    "You keep this CV: the translation is a new one. Credits are returned if it fails.",
  "cvs.translation.notEnough":
    "Balance: {balance, plural, one {# credit} other {# credits}}. You need {cost} to translate.",
  "cvs.translation.badge.en": "English",
  "cvs.translation.badge.fr": "French",
  "cvs.translation.card.en": "In English, {date}",
  "cvs.translation.card.fr": "In French, {date}",
  "cvs.translation.ready.en": "Your CV in English",
  "cvs.translation.ready.fr": "Your CV in French",
  "cvs.translation.waitHint":
    "You can leave this screen, it will be in My CVs.",
  "cvs.translation.failed": "The translation did not go through",
  "cvs.translation.back": "Back to My CVs",
  "cvs.errors.CV_ALREADY_IN_LANGUAGE":
    "This CV is already written in that language. Choose the other one.",
  "cvs.errors.TAILORED_CV_WITHOUT_OFFER":
    "This translation is not tied to a job offer. Start from an offer to get a score, a letter or to apply.",
  "cvs.errors.AI_TOO_MANY_REJECTIONS":
    "Too many requests were rejected today. No credit was taken. Try again tomorrow.",
};
