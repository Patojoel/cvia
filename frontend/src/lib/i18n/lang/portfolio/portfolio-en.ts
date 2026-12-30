import type { portfolioFrLang } from "./portfolio-fr";

export const portfolioEnLang: Record<keyof typeof portfolioFrLang, string> = {
  "portfolio.title": "Portfolio",
  "portfolio.title.mine": "My portfolio",
  "portfolio.cardHint": "Your work on one page to share",
  "portfolio.tileHint": "Your work",
  "portfolio.needCvTitle": "Your CV is missing",
  "portfolio.needCv":
    "Create your CV first: your portfolio takes your name, job and contact from it.",
  "portfolio.needCvAction": "Create my CV",
  "portfolio.share": "Share",
  "portfolio.preview.label": "Preview of your portfolio",
  "portfolio.example.1": "Custom order",
  "portfolio.example.2": "Season collection",
  "portfolio.example.3": "Recent work",
  "portfolio.journey.steps": "Steps",
  "portfolio.journey.step.style": "Style",
  "portfolio.journey.step.projects": "Work",
  "portfolio.journey.step.site": "My site",
  "portfolio.journey.quit": "Leave, your choices are kept",
  "portfolio.journey.projectsTitle":
    "{count, plural, =0 {Your work} one {# piece of work in your portfolio} other {# pieces of work in your portfolio}}",
  "portfolio.journey.skip": "Continue without a photo",
  "portfolio.journey.here": "Here is your portfolio",
  "portfolio.journey.change": "Change",
  "portfolio.journey.online": "Your portfolio is online",
  "portfolio.journey.finish": "Done",
  "portfolio.journey.needProject": "Add a piece of work to put it online.",
  "portfolio.style.question": "Which style is like you?",
  "portfolio.style.examples": "The photos are examples.",
  "portfolio.style.templates": "Designs",
  "portfolio.style.palettes": "Colours",
  "portfolio.style.take": "Take {name}",
  "portfolio.style.keep": "Keep this style",
  "portfolio.projects.add": "Add a piece of work",
  "portfolio.projects.emptyTitle": "Show your best piece of work",
  "portfolio.projects.emptyText":
    "Choose its photos, give it a name. That is all.",
  "portfolio.projects.addWithoutPhoto": "Add without a photo",
  "portfolio.projects.withoutPhoto": "Without a photo",
  "portfolio.projects.full":
    "You have 12 pieces of work. Remove one to add another.",
  "portfolio.photos.choose": "Choose photos",
  "portfolio.photos.title": "Photos",
  "portfolio.photos.count":
    "{count, plural, =0 {No photo} one {# photo} other {# photos}}",
  "portfolio.photos.add": "Add",
  "portfolio.photos.item": "Photo {number}",
  "portfolio.photos.remove": "Remove photo {number}",
  "portfolio.photos.failed": "Not sent",
  "portfolio.photos.retry": "Send again",
  "portfolio.photos.hint":
    "5 photos at most. They are made lighter on your phone before sending.",
  "portfolio.photos.unreadable":
    "A photo could not be read. Choose a JPEG, PNG or WebP photo.",
  "portfolio.photos.tooMany": "Only the first photos were kept: 5 at most.",
  "portfolio.project.window": "A piece of work",
  "portfolio.project.title": "Name of the work",
  "portfolio.project.titleRequired": "Give this work a name.",
  "portfolio.project.description": "In two sentences (optional)",
  "portfolio.project.more": "More details",
  "portfolio.project.role": "Your role (optional)",
  "portfolio.project.year": "Year (optional)",
  "portfolio.project.place": "Place or client (optional)",
  "portfolio.project.links": "Links (3 at most)",
  "portfolio.project.link": "Link {number}",
  "portfolio.project.linkHint":
    "An address starting with https, for example https://mysite.com",
  "portfolio.project.linkInvalid":
    "This address is not accepted. Write an https address of a real website.",
  "portfolio.project.addLink": "Add a link",
  "portfolio.project.removeLink": "Remove link {number}",
  "portfolio.project.add": "Add to my portfolio",
  "portfolio.project.save": "Save",
  "portfolio.project.done": "All done",
  "portfolio.project.savedButPhotos":
    "Your work is saved. A photo was not sent: send it again.",
  "portfolio.project.finishWithout": "Finish without this photo",
  "portfolio.project.delete": "Remove this work",
  "portfolio.project.deleteTitle": "Remove this work?",
  "portfolio.project.deleteText": "The work and its photos will be deleted.",
  "portfolio.project.deleteConfirm": "Yes, remove",
  "portfolio.project.keep": "Keep",
  "portfolio.assistant.title": "Have AI write the text",
  "portfolio.assistant.need":
    "First write the name and a few words about this work (30 characters at least).",
  "portfolio.assistant.refund":
    "AI rewrites your few words. The credit is returned if writing fails.",
  "portfolio.assistant.notEnough": "You need 1 more credit.",
  "portfolio.assistant.proposal": "Suggested text, please check it",
  "portfolio.assistant.use": "Use this text",
  "portfolio.assistant.keep": "Keep mine",
  "portfolio.assistant.failed":
    "The text could not be written. Your credit was returned.",
  "portfolio.page.view": "See my portfolio",
  "portfolio.page.projects": "Work",
  "portfolio.page.style": "Style",
  "portfolio.page.texts": "Texts",
  "portfolio.page.address": "Address",
  "portfolio.page.projectsValue":
    "{count, plural, =0 {None yet} one {# piece of work} other {# pieces of work}}",
  "portfolio.page.styleValue": "{template}, {palette}",
  "portfolio.page.textsValue": "Welcome line and introduction",
  "portfolio.page.offline": "Not online yet",
  "portfolio.viewer.offline": "Preview, not online yet",
  "portfolio.viewer.desktop": "Computer",
  "portfolio.viewer.phone": "Phone",
  "portfolio.texts.headline": "Welcome line",
  "portfolio.texts.headlineHint":
    "Large, at the top of your portfolio. If empty, your job is shown.",
  "portfolio.texts.intro": "Introduction",
  "portfolio.texts.introHint": "If empty, the summary of your CV is shown.",
  "portfolio.texts.sections": "Sections shown",
  "portfolio.texts.section.about": "About",
  "portfolio.texts.section.path": "Career",
  "portfolio.texts.section.skills": "Skills",
  "portfolio.texts.section.links": "Links",
  "portfolio.texts.save": "Save",
  "portfolio.address.label": "Your portfolio address",
  "portfolio.address.hint": "Letters, numbers and hyphens, 3 to 40 characters.",
  "portfolio.address.tooShort": "Write at least 3 characters.",
  "portfolio.address.current": "This is your current address.",
  "portfolio.address.free": "This address is available.",
  "portfolio.address.taken": "This address is not available.",
  "portfolio.address.use": "Take {address}",
  "portfolio.address.unknown":
    "The check is not answering. You can try to go online.",
  "portfolio.address.changeWarning": "The old address will stop working.",
  "portfolio.address.whatsappButton": "Show my number (WhatsApp button)",
  "portfolio.address.whatsappHint": "Your number will be visible.",
  "portfolio.address.noPhone": "Your CV has no number.",
  "portfolio.address.google": "Visible on Google",
  "portfolio.address.googleHint":
    "Anyone searching your name will be able to find this portfolio.",
  "portfolio.address.exposure": "What everyone will see",
  "portfolio.address.always": "Your name, job, town and email will be visible.",
  "portfolio.address.never":
    "Never shown: date of birth, nationality, family status and references.",
  "portfolio.address.save": "Keep this address",
  "portfolio.address.offline":
    "Once online, you can copy it, share it and add it to your CV.",
  "portfolio.address.copy": "Copy the address",
  "portfolio.address.copyFailed":
    "Could not copy. Press and hold the address to copy it.",
  "portfolio.address.share": "Share on WhatsApp",
  "portfolio.address.message": "Here is my portfolio:",
  "portfolio.address.addToCv": "Add to my CV",
  "portfolio.address.remove": "Take it off the web",
  "portfolio.address.removeTitle": "Take it off the web?",
  "portfolio.address.removeText":
    "It will stop working right away. The address stays reserved for your account.",
  "portfolio.address.removeConfirm": "Yes, remove it",
  "portfolio.address.keep": "Keep it online",
  "portfolio.publish.submit": "Go online",
  "portfolio.publish.done": "Online",
  "portfolio.errors.PORTFOLIO_NOT_FOUND":
    "First add a piece of work to your portfolio.",
  "portfolio.errors.PORTFOLIO_PROJECT_NOT_FOUND":
    "This work no longer exists. Go back to your portfolio.",
  "portfolio.errors.PORTFOLIO_IMAGE_NOT_FOUND": "This photo no longer exists.",
  "portfolio.errors.PORTFOLIO_TEMPLATE_UNKNOWN":
    "This design is not available. Choose another one.",
  "portfolio.errors.PORTFOLIO_PROJECT_INVALID":
    "Check the name and the length of the texts.",
  "portfolio.errors.PORTFOLIO_LINK_INVALID":
    "A link is not accepted. Write an https address of a real website.",
  "portfolio.errors.PORTFOLIO_PROJECT_LIMIT":
    "You have 12 pieces of work. Remove one to add another.",
  "portfolio.errors.PORTFOLIO_IMAGE_LIMIT":
    "This work already has 5 photos. Remove one.",
  "portfolio.errors.PORTFOLIO_IMAGE_INVALID":
    "This photo is not accepted. Choose a JPEG, PNG or WebP photo.",
  "portfolio.errors.PROJECT_DESCRIPTION_NOT_FOUND":
    "This suggested text no longer exists. Ask again.",
  "portfolio.errors.INSUFFICIENT_CREDITS":
    "You do not have enough credits. Top up, then try again.",
  "portfolio.errors.AI_UNAVAILABLE":
    "The assistant is not answering. Try again in a moment.",
  "portfolio.errors.AI_OUTPUT_REJECTED":
    "The text added facts. Say more about what you did, then try again.",
  "portfolio.errors.AI_TOO_MANY_REJECTIONS":
    "Too many requests were rejected today. No credit was taken. Try again tomorrow.",
  "portfolio.errors.TOO_MANY_REQUESTS":
    "Too many requests. Try again in an hour.",
  "portfolio.errors.PORTFOLIO_ADDRESS_TAKEN":
    "This address was just taken. Choose another one.",
  "portfolio.errors.PORTFOLIO_ADDRESS_INVALID":
    "This address is not accepted. Choose another one.",
  "portfolio.errors.PORTFOLIO_NOT_READY":
    "A CV and a piece of work are needed to put the portfolio online.",
};
