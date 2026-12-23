export const CANDIDATE_ROUTES = {
  base: "/app",
  cvs: "cvs",
  globalCv: "cv",
  cvGuided: "cv/guided",
  cvImport: "cv/import",
  cvImportReview: "cv/imports/:importId",
  aiJob: "cv/jobs/:jobId",
  cvPhotoEdit: "cv/photo",
  cvRetouch: "cv/photo/retouch",
  cvRetouchResult: "cv/photo/retouch/result",
  cvEdit: "cv/edit",
  cvLayout: "cv/layout",
  newOffer: "offers/new",
  offer: "offers/:offerId",
  tailoredCv: "cvs/tailored/:tailoredCvId",
  tailoredCvEdit: "cvs/tailored/:tailoredCvId/edit",
  tailoredCvLetter: "cvs/tailored/:tailoredCvId/letter",
  credits: "credits",
  payPack: "credits/pay/:packId",
  payment: "credits/payments/:paymentId",
  profile: "profile",
} as const;

/** Liens absolus de l'espace candidat, pour `Link` et `navigate`. */
export const candidatePaths = {
  cvs: `${CANDIDATE_ROUTES.base}/cvs`,
  globalCv: `${CANDIDATE_ROUTES.base}/cv`,
  cvGuided: `${CANDIDATE_ROUTES.base}/cv/guided`,
  /** UC-063 : les questions ciblées, puis le CV adapté à cette offre. */
  cvGuidedForOffer: (offerId: string, language: "fr" | "en") =>
    `${CANDIDATE_ROUTES.base}/cv/guided?offer=${encodeURIComponent(offerId)}&language=${language}`,
  cvImport: `${CANDIDATE_ROUTES.base}/cv/import`,
  cvPhoto: `${CANDIDATE_ROUTES.base}/cv/import?photo=1`,
  cvImportReview: (importId: string) =>
    `${CANDIDATE_ROUTES.base}/cv/imports/${encodeURIComponent(importId)}`,
  aiJob: (jobId: string) =>
    `${CANDIDATE_ROUTES.base}/cv/jobs/${encodeURIComponent(jobId)}`,
  cvPhotoEdit: `${CANDIDATE_ROUTES.base}/cv/photo`,
  cvRetouch: `${CANDIDATE_ROUTES.base}/cv/photo/retouch`,
  cvRetouchResult: `${CANDIDATE_ROUTES.base}/cv/photo/retouch/result`,
  cvEdit: `${CANDIDATE_ROUTES.base}/cv/edit`,
  cvLayout: `${CANDIDATE_ROUTES.base}/cv/layout`,
  newOffer: `${CANDIDATE_ROUTES.base}/offers/new`,
  newOfferFrom: (source: "link" | "capture" | "text") =>
    `${CANDIDATE_ROUTES.base}/offers/new?source=${source}`,
  offer: (offerId: string) =>
    `${CANDIDATE_ROUTES.base}/offers/${encodeURIComponent(offerId)}`,
  tailoredCv: (tailoredCvId: string) =>
    `${CANDIDATE_ROUTES.base}/cvs/tailored/${encodeURIComponent(tailoredCvId)}`,
  tailoredCvEdit: (tailoredCvId: string) =>
    `${CANDIDATE_ROUTES.base}/cvs/tailored/${encodeURIComponent(tailoredCvId)}/edit`,
  tailoredCvLetter: (tailoredCvId: string) =>
    `${CANDIDATE_ROUTES.base}/cvs/tailored/${encodeURIComponent(tailoredCvId)}/letter`,
  credits: `${CANDIDATE_ROUTES.base}/credits`,
  profile: `${CANDIDATE_ROUTES.base}/profile`,
  payPack: (packId: string) =>
    `${CANDIDATE_ROUTES.base}/credits/pay/${encodeURIComponent(packId)}`,
  payment: (paymentId: string) =>
    `${CANDIDATE_ROUTES.base}/credits/payments/${encodeURIComponent(paymentId)}`,
} as const;
