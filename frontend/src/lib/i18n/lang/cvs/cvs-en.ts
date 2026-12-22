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
};
