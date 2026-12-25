import type { documentsFrLang } from "./documents-fr";

export const documentsEnLang: Record<keyof typeof documentsFrLang, string> = {
  "documents.actions.title": "Layout",
  "documents.actions.layout": "Layout template",
  "documents.actions.layoutValue":
    "{template}, {photo, select, yes {with photo} other {without photo}}",
  "documents.actions.photo": "My photo",
  "documents.actions.noPhoto": "No photo yet",
  "documents.actions.originalPhoto": "Original photo",
  "documents.actions.retouchedPhoto": "Retouched photo",
  "documents.actions.download": "Download",
  "documents.templates.classic": "Classic",
  "documents.templates.modern": "Modern",
  "documents.templates.compact": "Compact",
  "documents.templates.elegant": "Elegant",
  "documents.formats.africa_fr.name": "French-speaking Africa",
  "documents.formats.africa_fr.hint":
    "Photo, date of birth, nationality, marital status",
  "documents.formats.africa_en.name": "English-speaking Africa",
  "documents.formats.africa_en.hint": '"Referees" section, optional photo',
  "documents.formats.france.name": "France",
  "documents.formats.france.hint": "Optional photo, no age or marital status",
  "documents.formats.canada.name": "Canada",
  "documents.formats.canada.hint": "No photo or personal details",
  "documents.formats.usa.name": "United States",
  "documents.formats.usa.hint": '"Summary" first, no photo or age',
  "documents.format.heading": "Where are you sending this CV?",
  "documents.format.intro":
    "Each country has its customs: photo, personal details. The content of your CV stays the same.",
  "documents.format.suggested":
    "{format} is suggested for your country ({country}). What a format does not show stays in your global CV.",
  "documents.format.next": "Choose the template",
  "documents.template.title": "CV template",
  "documents.template.previewAlt": "Preview of the first page of the CV",
  "documents.template.showPhoto": "Show my photo",
  "documents.template.photoAllowed": "Your photo appears at the top of the CV",
  "documents.template.photoMissing": "Add a photo first",
  "documents.template.photoForbidden":
    "No photo in this format, as is customary",
  "documents.template.addPhoto": "Add",
  "documents.template.free": "Changing template is free",
  "documents.template.next": "Download",
  "documents.download.title": "Download my CV",
  "documents.download.change": "Change",
  "documents.download.pdf": "PDF",
  "documents.download.word": "Word",
  "documents.download.language": "Heading language",
  "documents.download.fr": "Français",
  "documents.download.en": "English",
  "documents.download.pdfHint":
    "Text readable by recruiters' screening software",
  "documents.download.wordHint":
    "The same content in a simple layout, without photo, that you can edit",
  "documents.download.pdfButton": "Download the PDF · free",
  "documents.download.wordButton": "Download the Word file · free",
  "documents.download.share": "Share (WhatsApp, email)",
  "documents.download.downloaded": "File saved on your phone.",
  "documents.download.shared": "File shared.",
  "documents.layout.template": "Template",
  "documents.layout.format": "Format",
  "documents.layout.photo": "Photo",
  "documents.layout.titles": "Headings",
  "documents.layout.titlesHint":
    "Language of the CV headings (Experience, Education…). The content does not change.",
  "documents.layout.pdf": "PDF",
  "documents.photo.title": "My photo",
  "documents.photo.heading": "Crop your photo",
  "documents.photo.intro":
    "Face centred, plain background, professional outfit. It only appears on formats with a photo.",
  "documents.photo.emptyTitle": "Add a photo",
  "documents.photo.dragHint": "Drag to place your face",
  "documents.photo.zoom": "Size",
  "documents.photo.camera": "Take a photo",
  "documents.photo.gallery": "Gallery",
  "documents.photo.save": "Save the photo",
  "documents.photo.cancel": "Cancel",
  "documents.photo.current": "Your current photo",
  "documents.photo.remove": "Remove my photo",
  "documents.photo.formats": "JPEG, PNG or WebP · free",
  "documents.photo.retouch": "Professional retouch",
  "documents.photo.retouchHint":
    "Plain background, light, outfit · {cost} credits",
  "documents.photo.unreadable":
    "This image does not open. Choose a JPEG, PNG or WebP photo.",
  "documents.retouch.heading": "A studio photo, from your phone",
  "documents.retouch.intro":
    "Your face is not changed. You keep the original if you do not like the result.",
  "documents.retouch.before": "Before",
  "documents.retouch.base": "Plain background, light and sharpness",
  "documents.retouch.included": "Included",
  "documents.retouch.attire": "Professional outfit (jacket)",
  "documents.retouch.privacy":
    "Your photo is sent to our AI service for the retouch.",
  "documents.retouch.button": "Retouch my photo · {cost} credits",
  "documents.retouch.keep": "Keep my photo as it is",
  "documents.retouch.notEnough":
    "The retouch needs {cost} credits and you have {balance} left. Top up to continue.",
  "documents.retouch.topUp": "Top up my credits",
  "documents.retouchResult.title": "Your retouched photo",
  "documents.retouchResult.after": "After",
  "documents.retouchResult.original": "Original",
  "documents.retouchResult.onCv": "This is your CV with this photo",
  "documents.retouchResult.keepShown": "Keep this photo",
  "documents.retouchResult.spent":
    "{cost} credits used. The original stays available: you can go back to it at any time.",
  "documents.retouchResult.use": "Use the retouched photo",
  "documents.retouchResult.keep": "Keep the original",
  "documents.retouchResult.missing":
    "No retouch for this photo. A new photo removes the previous retouch.",
  "documents.errors.PHOTO_NOT_SUPPORTED":
    "This photo is not accepted. Choose a JPEG, PNG or WebP image under 2 MB.",
  "documents.errors.CV_PHOTO_NOT_FOUND":
    "You do not have a photo yet. Add one first.",
  "documents.errors.PHOTO_RETOUCH_MISSING":
    "This photo has not been retouched yet.",
  "documents.errors.PHOTO_CHANGED":
    "Your photo changed during the retouch. Start the retouch again on the new photo.",
  "documents.errors.CV_TEMPLATE_NOT_AVAILABLE":
    "This template is not offered in your country. Choose another one.",
  "documents.errors.CV_FORMAT_UNKNOWN":
    "This format does not exist. Choose one from the list.",
  "documents.errors.GLOBAL_CV_NOT_FOUND":
    "Create your global CV first to download it.",
  "documents.errors.INSUFFICIENT_CREDITS":
    "Your balance is too low. Top up your credits to continue.",
  "documents.errors.IDEMPOTENCY_KEY_REUSED":
    "This request was already sent with other settings. Try again.",
  "documents.errors.CONCURRENCY_CONFLICT":
    "Your photo changed on another device. Reload the page.",
  "documents.errors.AI_UNAVAILABLE":
    "The retouch is temporarily unavailable. Try again in a moment.",
  "documents.errors.TOO_MANY_REQUESTS":
    "Too many requests in a short time. Wait a little, then try again.",
  "documents.layout.style": "Style",
  "documents.style.colors.accent": "Main colour (headings, lines, band)",
  "documents.style.colors.textColor": "Text colour",
  "documents.style.colors.background": "Background colour",
  "documents.style.templateColor": "Template's",
  "documents.style.custom": "Other",
  "documents.style.customLabel": "Pick another colour: {role}",
  "documents.style.unreadable.accent":
    "This main colour is not readable enough on the background.",
  "documents.style.unreadable.textColor":
    "This text is not readable enough on the background.",
  "documents.style.unreadable.background":
    "This background is too dark for the text.",
  "documents.style.useSuggestion": "Use {color}",
  "documents.style.printNote":
    "The background stays in the PDF. A light colour reads well, even printed on white paper.",
  "documents.style.font": "Font",
  "documents.style.size": "Text size",
  "documents.style.sizes.small": "Small",
  "documents.style.sizes.normal": "Normal",
  "documents.style.sizes.large": "Large",
  "documents.style.spacing": "Spacing",
  "documents.style.spacings.tight": "Tight",
  "documents.style.spacings.normal": "Normal",
  "documents.style.spacings.airy": "Airy",
  "documents.style.photoShape": "Photo shape",
  "documents.style.shapes.square": "Square",
  "documents.style.shapes.round": "Round",
  "documents.style.reset": "Back to the template settings",
  "documents.style.free": "Free. Your settings stay when you change template.",
  "documents.errors.CV_STYLE_INVALID":
    "This setting does not exist. Reload the page and try again.",
  "documents.errors.CV_COLOR_UNREADABLE":
    "This colour is not readable enough on the background. Pick a darker or lighter one.",
  "documents.formats.europass.name": "Europass",
  "documents.formats.europass.hint":
    "European order, languages first, optional photo",
  "documents.errors.AI_TOO_MANY_REJECTIONS":
    "Too many requests were rejected today. No credit was taken. Try again tomorrow.",
};
