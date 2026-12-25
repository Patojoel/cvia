import type { portfolioFrLang } from "./portfolio-fr";

export const portfolioEnLang: Record<keyof typeof portfolioFrLang, string> = {
  "portfolio.title": "Portfolio",
  "portfolio.intro.heading": "Show your work",
  "portfolio.intro.text":
    "A free page with your projects. Your name, job, contact details and skills come from your main CV.",
  "portfolio.cardHint": "Your projects on a page you can share",
  "portfolio.tileHint": "Your work",
  "portfolio.needCv":
    "Create your main CV first: the page takes your name and contact details from it.",
  "portfolio.needCvAction": "Create my CV",
  "portfolio.template.heading": "Page style",
  "portfolio.template.developer": "Developer",
  "portfolio.template.designer": "Designer",
  "portfolio.template.communication": "Communication",
  "portfolio.template.architecture": "Architecture and building",
  "portfolio.template.photo_video": "Photo and video",
  "portfolio.template.general": "General",
  "portfolio.template.developerHint":
    "Your skills, then role and links first for each project.",
  "portfolio.template.designerHint": "Images first, as squares.",
  "portfolio.template.communicationHint":
    "A large introduction, with your text before images.",
  "portfolio.template.architectureHint": "The project name, then large images.",
  "portfolio.template.photo_videoHint": "Images first, tall and large.",
  "portfolio.template.generalHint": "Title, description, images, then links.",
  "portfolio.about.label": "Introduction",
  "portfolio.about.hint":
    "Optional. Without it, the page shows your CV summary.",
  "portfolio.about.save": "Save introduction",
  "portfolio.count": "{count} of {max}",
  "portfolio.projects.heading": "Projects",
  "portfolio.projects.add": "Add a project",
  "portfolio.projects.full": "You have 12 projects. Remove one to add another.",
  "portfolio.projects.emptyTitle": "No project yet",
  "portfolio.projects.emptyText":
    "Add something you made: a website, a building site, a campaign, a photo story.",
  "portfolio.projects.images":
    "{count, plural, =0 {No image} one {# image} other {# images}}",
  "portfolio.link.open": "A public link is open.",
  "portfolio.link.none": "No public link yet.",
  "portfolio.share": "View and share",
  "portfolio.share.needProject": "Add a project to share your portfolio.",
  "portfolio.project.new": "New project",
  "portfolio.project.title": "Project title",
  "portfolio.project.titleRequired": "Give the project a title.",
  "portfolio.project.role": "Your role (optional)",
  "portfolio.project.description": "Description (optional)",
  "portfolio.project.links": "Links (3 at most)",
  "portfolio.project.link": "Link {number}",
  "portfolio.project.linkHint":
    "An address starting with https, for example https://mysite.com",
  "portfolio.project.linkInvalid":
    "This address is not accepted. Write the https address of a real website.",
  "portfolio.project.addLink": "Add a link",
  "portfolio.project.removeLink": "Remove link {number}",
  "portfolio.project.save": "Save project",
  "portfolio.project.saved": "Project saved.",
  "portfolio.project.draftKept":
    "Your changes stay on this phone until you save them.",
  "portfolio.project.delete": "Remove this project",
  "portfolio.project.deleteTitle": "Remove this project?",
  "portfolio.project.deleteText": "The project and its images will be deleted.",
  "portfolio.project.deleteConfirm": "Yes, remove",
  "portfolio.project.keep": "Keep",
  "portfolio.images.heading": "Images",
  "portfolio.images.saveFirst": "Save the project to add images.",
  "portfolio.images.add": "Add images",
  "portfolio.images.hint":
    "5 images at most. They are made lighter on your phone before sending.",
  "portfolio.images.item": "Image {number}",
  "portfolio.images.remove": "Remove image {number}",
  "portfolio.images.waiting": "Waiting",
  "portfolio.images.failed": "Not sent",
  "portfolio.images.retry": "Send again",
  "portfolio.images.discard": "Discard",
  "portfolio.images.unreadable":
    "An image could not be read. Choose a JPEG, PNG or WebP picture.",
  "portfolio.images.tooMany":
    "Only the first images were kept: 5 at most per project.",
  "portfolio.assistant.title": "Have the description written",
  "portfolio.assistant.notes": "Say what you did",
  "portfolio.assistant.notesHint":
    "At least 30 characters. Example: I built a bakery website, with orders through WhatsApp.",
  "portfolio.assistant.needTitle": "Write the project title first.",
  "portfolio.assistant.refund": "The credit is returned if writing fails.",
  "portfolio.assistant.notEnough": "You need 1 credit.",
  "portfolio.assistant.proposal": "Suggested text, to check",
  "portfolio.assistant.use": "Use this text",
  "portfolio.assistant.keep": "Keep mine",
  "portfolio.assistant.failed":
    "The description could not be written. Your credit was returned.",
  "portfolio.errors.PORTFOLIO_NOT_FOUND":
    "Add a project to your portfolio first.",
  "portfolio.errors.PORTFOLIO_PROJECT_NOT_FOUND":
    "This project no longer exists. Go back to your portfolio.",
  "portfolio.errors.PORTFOLIO_IMAGE_NOT_FOUND": "This image no longer exists.",
  "portfolio.errors.PORTFOLIO_TEMPLATE_UNKNOWN":
    "This style is not available. Choose another one.",
  "portfolio.errors.PORTFOLIO_PROJECT_INVALID":
    "Check the title and the length of your texts.",
  "portfolio.errors.PORTFOLIO_LINK_INVALID":
    "A link is not accepted. Write the https address of a real website.",
  "portfolio.errors.PORTFOLIO_PROJECT_LIMIT":
    "You have 12 projects. Remove one to add another.",
  "portfolio.errors.PORTFOLIO_IMAGE_LIMIT":
    "This project already has 5 images. Remove one.",
  "portfolio.errors.PORTFOLIO_IMAGE_INVALID":
    "This image is not accepted. Choose a JPEG, PNG or WebP picture.",
  "portfolio.errors.PROJECT_DESCRIPTION_NOT_FOUND":
    "This suggested text no longer exists. Ask again.",
  "portfolio.errors.INSUFFICIENT_CREDITS":
    "You do not have enough credits. Top up, then try again.",
  "portfolio.errors.AI_UNAVAILABLE":
    "The assistant is not answering. Try again shortly.",
  "portfolio.errors.AI_OUTPUT_REJECTED":
    "The text added facts. Say more about what you did, then try again.",
  "portfolio.errors.AI_TOO_MANY_REJECTIONS":
    "Too many requests were rejected today. No credit was taken. Try again tomorrow.",
  "portfolio.errors.TOO_MANY_REQUESTS":
    "Too many requests. Try again in an hour.",
};
