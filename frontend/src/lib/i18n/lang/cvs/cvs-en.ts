import type { cvsFrLang } from "./cvs-fr";

export const cvsEnLang: Record<keyof typeof cvsFrLang, string> = {
  "cvs.cost": "{count, plural, one {# credit} other {# credits}}",
  "cvs.balance": "Balance: {count, plural, one {# credit} other {# credits}}",
  "cvs.balanceAfter":
    "After: {count, plural, one {# credit} other {# credits}}",
  "cvs.topUp": "Top up my credits",
  "cvs.chooser.description":
    "Your base CV. Every CV tailored to a job offer starts from it. Choose how to begin.",
  "cvs.chooser.resume": "Resume my answers",
  "cvs.chooser.guidedBody":
    "One question at a time, written or spoken. About 10 minutes.",
  "cvs.chooser.guidedMeta": "Recommended · {cost} at the end",
  "cvs.chooser.importBody":
    "An old CV in PDF or Word, 10 MB at most. You check everything before saving.",
  "cvs.chooser.photoBody":
    "A sharp, flat, well-lit photo. The text is read for you.",
  "cvs.chooser.reassurance":
    "Nothing is charged before the end. Your answers are kept: you can stop and come back later.",
  "cvs.sections.identity": "Identity",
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
  "cvs.global.score": "Quality score: {value} out of 100",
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
  "cvs.tailor.topUp": "Top up my credits",
  "cvs.tailored.generating.title": "Your CV is being prepared",
  "cvs.tailored.generating.text":
    "Less than 30 seconds. You can leave this screen: the CV will wait for you in My CVs.",
  "cvs.tailored.failed.title": "The CV could not be prepared",
  "cvs.tailored.failed.refund": "Your credits have been refunded.",
  "cvs.tailored.failed.back": "Back to the offer",
  "cvs.tailored.createdOn": "Created on {date}",
  "cvs.tailored.previewLabel": "Tailored CV preview",
  "cvs.tailored.scoreTitle": "Match with the offer",
  "cvs.tailored.scoreBefore": "Main CV",
  "cvs.tailored.scoreAfter": "Tailored CV",
  "cvs.tailored.gain": "{gain} points gained by tailoring.",
  "cvs.tailored.missingTitle": "Asked by the offer, missing from your CV",
  "cvs.tailored.missingHint":
    "Do you have these skills? Add them to your main CV: nothing is added for you.",
  "cvs.tailored.pdf": "Download as PDF",
  "cvs.tailored.word": "Word",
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
  "cvs.tailored.card.generating": "Being prepared · {date}",
  "cvs.tailored.card.ready": "Score {score} out of 100 · {date}",
  "cvs.tailored.card.failed": "Failed, credits refunded · {date}",
  "cvs.errors.TAILORED_CV_NOT_FOUND":
    "This tailored CV no longer exists. Find your CVs in My CVs.",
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
  "cvs.edit.close": "Close",
  "cvs.edit.tabEdit": "Edit",
  "cvs.edit.tabPreview": "Preview",
  "cvs.edit.live": "live",
  "cvs.edit.openPreview": "See the CV preview",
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
  "cvs.overview.saved": "Main CV saved",
  "cvs.overview.savedOn": "Saved on {date}",
  "cvs.overview.score": "Score {value} out of 100",
  "cvs.overview.edit": "Edit the CV",
  "cvs.overview.delete": "Delete the CV",
  "cvs.overview.openLayout": "Layout and download",
  "cvs.overview.previewLabel": "Preview of your CV",
  "cvs.overview.tips": "Tips to raise the score",
  "cvs.overview.deleteTitle": "Delete your main CV?",
  "cvs.overview.deleteText":
    "The CV, its photo and its layout will be erased. Credits already spent are not refunded.",
  "cvs.overview.deleteHint":
    "To make a new one: guided questions or import (3 credits), or typing it yourself (free).",
  "cvs.overview.deleteConfirm": "Delete my CV",
  "cvs.overview.deleteCancel": "Cancel",
  "cvs.tips.COMPLETE_IDENTITY":
    "Complete your identity: name, target job, city and a way to contact you.",
  "cvs.tips.ADD_SUMMARY": "Add a 3-line summary at the top of the CV.",
  "cvs.tips.LENGTHEN_SUMMARY":
    "Expand your summary: what you can do and what you are looking for.",
  "cvs.tips.ADD_EXPERIENCE":
    "Add at least one experience, even an internship or a small job.",
  "cvs.tips.DETAIL_MISSIONS": "Describe at least two tasks per job.",
  "cvs.tips.QUANTIFY_ACHIEVEMENT":
    "Quantify an achievement from your last job.",
  "cvs.tips.ADD_EDUCATION": "Add your degree or most recent training.",
  "cvs.tips.ADD_SKILLS": "List at least 5 skills.",
  "cvs.tips.ADD_LANGUAGE_LEVEL": "State your level in each language.",
  "cvs.tips.ADD_PROJECT": "Add a project or a volunteering commitment.",
  "cvs.tips.TAILOR_TO_EACH_OFFER":
    "Tailor your CV to each offer before applying.",
  "cvs.tips.PROOFREAD": "Proofread the spelling of company and school names.",
  "cvs.tips.KEEP_IT_SHORT": "Keep sentences short: recruiters read fast.",
  "cvs.tips.other": "Read your CV again before sending it.",
  "cvs.guided.hints.fullName": "As it should appear at the top of the CV.",
  "cvs.guided.hints.headline":
    "Examples: Accountant, Delivery driver, Web developer.",
  "cvs.guided.hints.city": "E.g. Douala, Cameroon.",
  "cvs.guided.questions.identity.fullName.title": "What is your name?",
  "cvs.guided.questions.identity.fullName.body":
    "It appears at the top of the CV.",
  "cvs.guided.questions.identity.headline.title":
    "What job are you looking for?",
  "cvs.guided.questions.identity.headline.body":
    "It appears under your name. You can change it for each offer.",
  "cvs.guided.questions.identity.city.title": "Where do you live?",
  "cvs.guided.questions.identity.city.body": "The city is enough.",
  "cvs.guided.questions.identity.contact.title":
    "How can a recruiter reach you?",
  "cvs.guided.questions.identity.contact.body":
    "A phone number or an email, or both.",
  "cvs.guided.questions.summary.text.title":
    "Introduce yourself in a few lines",
  "cvs.guided.questions.summary.text.body":
    "What you can do and what you are looking for. Write as you speak: you can ask for a rewording.",
  "cvs.guided.questions.experiences.list.title": "Where have you worked?",
  "cvs.guided.questions.experiences.list.body":
    "Most recent first. Internships and small jobs count.",
  "cvs.guided.questions.educations.list.title": "Which degrees do you hold?",
  "cvs.guided.questions.educations.list.body":
    "The degree, the school and the year.",
  "cvs.guided.questions.skills.list.title": "What can you do?",
  "cvs.guided.questions.skills.list.body":
    "Software, tools, licences, know-how.",
  "cvs.guided.questions.languages.list.title": "Which languages do you speak?",
  "cvs.guided.questions.languages.list.body": "With your level in each.",
  "cvs.guided.questions.projects.list.title": "Have you led any projects?",
  "cvs.guided.questions.projects.list.body":
    "A study, personal or community project.",
  "cvs.guided.questions.volunteering.list.title": "Do you volunteer?",
  "cvs.guided.questions.volunteering.list.body":
    "Association, church, club, neighbourhood.",
  "cvs.guided.questions.interests.list.title": "What are your interests?",
  "cvs.guided.questions.interests.list.body": "Two or three are enough.",
  "cvs.guided.progress": "Section {section} of {total} · {name}",
  "cvs.guided.question": "Question {n} of {total}",
  "cvs.guided.back": "Back",
  "cvs.guided.skip": "Skip this question",
  "cvs.guided.next": "Next",
  "cvs.guided.keptHint": "Each answer is saved: you can come back later.",
  "cvs.guided.allSections": "All sections",
  "cvs.guided.finishTitle": "Your answers are ready",
  "cvs.guided.finishBody":
    "Tap a section to review it. Skipped sections can be filled in later.",
  "cvs.guided.skipped": "Skipped",
  "cvs.guided.entries": "{count}",
  "cvs.guided.notEnough":
    "Your balance is too low. Top up your credits: your answers stay saved.",
  "cvs.guided.create": "Create my CV · {cost}",
  "cvs.import.title": "Import my CV",
  "cvs.import.photoTitle": "Photograph my CV",
  "cvs.import.body":
    "We read your old CV and sort it section by section. You check everything before saving.",
  "cvs.import.choose": "Choose a file",
  "cvs.import.takePhoto": "Take a photo",
  "cvs.import.fileHint": "PDF or Word (.docx), 10 MB at most",
  "cvs.import.photoHint": "A sharp, flat, well-lit photo",
  "cvs.import.problems.tooLarge": "File too large: 10 MB at most.",
  "cvs.import.problems.empty": "This file is empty.",
  "cvs.import.ready": "{size} KB · ready to import",
  "cvs.import.useFile": "Choose a file instead",
  "cvs.import.usePhoto": "Take a photo instead",
  "cvs.import.refund":
    "Reading takes about 20 seconds. If it fails, your credits are refunded.",
  "cvs.import.start": "Import · {cost}",
  "cvs.job.readingTitle": "Reading your CV…",
  "cvs.job.composingTitle": "Creating your CV…",
  "cvs.job.retouchingTitle": "Retouching your photo…",
  "cvs.job.wait":
    "This takes a few seconds. You can leave this screen: the work goes on.",
  "cvs.job.failedTitle": "It did not work",
  "cvs.job.refunded": "Your credits have been refunded.",
  "cvs.job.back": "Back to My CVs",
  "cvs.review.title": "Check the import",
  "cvs.review.body": "Fix what is wrong, fill in what is missing, then save.",
  "cvs.review.points":
    "{count, plural, one {# point to check} other {# points to check}}",
  "cvs.review.free": "The import credits are already counted. Saving is free.",
  "cvs.review.save": "Save my global CV",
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
  "cvs.improve.text.closed": "",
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
  "cvs.improve.start":
    "Propose · {credits, plural, one {# credit} other {# credits}}",
  "cvs.improve.notEnough":
    "You need {credits, plural, one {# credit} other {# credits}}. Top up to continue.",
  "cvs.improve.topUp": "Top up my credits",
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
  "cvs.improve.sectionButton":
    "Improve with AI · {credits, plural, one {# credit} other {# credits}}",
  "cvs.improve.offerTitle": "Improve my CV with AI",
  "cvs.improve.offerText":
    "Headline, summary, skills and other texts rewritten with your information. Experience and diplomas stay as they are.",
  "cvs.improve.offerButton":
    "Improve · {credits, plural, one {# credit} other {# credits}}",
  "cvs.improve.later": "Later",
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
  "cvs.overview.actions": "What do you want to do?",
  "cvs.overview.editHint":
    "Change the text, section by section, with the preview. Free.",
  "cvs.overview.openLayoutHint":
    "Template, colours, format, photo, then PDF or Word. Free.",
  "cvs.overview.deleteRowHint":
    "Erases the CV, its photo and its layout. Credits spent are not returned.",
  "cvs.overview.adviceButton": "{count, plural, one {# tip} other {# tips}}",
  "cvs.overview.adviceText":
    "Follow these tips to reach 100. Fix opens the right section; it is free.",
  "cvs.overview.adviceEdit": "Fix",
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
    "You do not have a global CV yet. Answer a few targeted questions about this offer: we create your global CV, then the tailored CV.",
  "cvs.tailor.guidedCta":
    "Answer the questions · {count, plural, one {# credit} other {# credits}} at the end",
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
  "cvs.guided.finishBodyOffer":
    "Tap a section to review it. Create saves your global CV, then tailors it to the offer.",
  "cvs.guided.createForOffer": "Create and tailor my CV · {cost}",
  "cvs.letter.title": "Cover letter",
  "cvs.letter.tone": "Tone",
  "cvs.letter.tone.formal": "Formal",
  "cvs.letter.tone.administrative": "Administrative",
  "cvs.letter.tone.modern": "Modern",
  "cvs.letter.toneHint.formal": "Classic and polite, for most companies.",
  "cvs.letter.toneHint.administrative":
    "Plain and by the rules, for a public exam or an administration.",
  "cvs.letter.toneHint.modern": "Direct and warm, for a start-up or an NGO.",
  "cvs.letter.write":
    "Write the letter · {count, plural, one {# credit} other {# credits}}",
  "cvs.letter.empty.title": "No letter yet",
  "cvs.letter.empty.text":
    "The letter uses the facts of this CV and the target offer, without inventing anything.",
  "cvs.letter.writing.title": "Writing the letter",
  "cvs.letter.writing.text":
    "A few seconds. You can leave this screen, the letter will wait for you.",
  "cvs.letter.failed.refund": "Your credits have been refunded.",
  "cvs.letter.failed.retry": "Try again",
  "cvs.letter.failed.kept": "Your tailored CV is kept.",
  "cvs.letter.meta": "{tone} tone · edited on {date}",
  "cvs.letter.editLabel": "Letter text",
  "cvs.letter.editHint":
    "{count} / {max} characters. Editing the letter is free.",
  "cvs.letter.editCancel": "Cancel",
  "cvs.letter.editSave": "Save",
  "cvs.letter.edit": "Edit",
  "cvs.letter.copy": "Copy",
  "cvs.letter.copied": "Letter copied",
  "cvs.letter.whatsapp": "WhatsApp",
  "cvs.letter.changeTone": "Change tone",
  "cvs.letter.versions": "Versions",
  "cvs.letter.word": "Word",
  "cvs.letter.pdf": "PDF",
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
};
