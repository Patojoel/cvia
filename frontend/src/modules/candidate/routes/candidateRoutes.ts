/** Dans `?cv=` : postuler avec le CV global. */
export const GLOBAL_CV_CHOICE = "global";

export const CANDIDATE_ROUTES = {
  base: "/app",
  welcome: "welcome",
  cvs: "cvs",
  portfolio: "cvs/portfolio",
  portfolioCreate: "cvs/portfolio/create",
  /** Les anciennes pages du portfolio : elles mènent à « Mon portfolio ». */
  portfolioOld: "cvs/portfolio/*",
  globalCv: "cv",
  cvGuided: "cv/guided",
  cvReady: "cv/ready",
  cvImport: "cv/import",
  cvImportReview: "cv/imports/:importId",
  aiJob: "cv/jobs/:jobId",
  cvPhotoEdit: "cv/photo",
  cvRetouch: "cv/photo/retouch",
  cvRetouchResult: "cv/photo/retouch/result",
  cvEdit: "cv/edit",
  cvLayout: "cv/layout",
  newOffer: "offers/new",
  findOffers: "offers/search",
  jobSearch: "offers/searches/:searchId",
  offer: "offers/:offerId",
  offerQuestions: "offers/:offerId/questions",
  apply: "offers/:offerId/apply",
  applications: "applications",
  application: "applications/:applicationId",
  applicationSent: "applications/:applicationId/sent",
  applicationFollowUp: "applications/:applicationId/follow-up",
  tailoredCv: "cvs/tailored/:tailoredCvId",
  tailoredCvChanges: "cvs/tailored/:tailoredCvId/changes",
  tailoredCvEdit: "cvs/tailored/:tailoredCvId/edit",
  tailoredCvLetter: "cvs/tailored/:tailoredCvId/letter",
  credits: "credits",
  payPack: "credits/pay/:packId",
  payment: "credits/payments/:paymentId",
  referral: "referral",
  alerts: "alerts",
  newAlert: "alerts/new",
  alert: "alerts/:alertId",
  profile: "profile",
} as const;

/** Liens absolus de l'espace candidat, pour `Link` et `navigate`. */
export const candidatePaths = {
  home: CANDIDATE_ROUTES.base,
  welcome: `${CANDIDATE_ROUTES.base}/welcome`,
  cvs: `${CANDIDATE_ROUTES.base}/cvs`,
  portfolio: `${CANDIDATE_ROUTES.base}/cvs/portfolio`,
  /** UC-116 : le parcours guidé, à l'étape demandée ou là où il en était. */
  portfolioCreate: (step?: "style" | "projects" | "site") =>
    `${CANDIDATE_ROUTES.base}/cvs/portfolio/create${step ? `?step=${step}` : ""}`,
  globalCv: `${CANDIDATE_ROUTES.base}/cv`,
  cvGuided: `${CANDIDATE_ROUTES.base}/cv/guided`,
  /** Sans CV, une offre passe par la création gratuite, puis on revient à l'offre. */
  cvGuidedForOffer: (offerId: string) =>
    `${CANDIDATE_ROUTES.base}/cv/guided?offer=${encodeURIComponent(offerId)}`,
  /** Après un import : les mêmes étapes, déjà remplies, à vérifier. */
  cvGuidedCheck: `${CANDIDATE_ROUTES.base}/cv/guided?check=1`,
  cvReady: `${CANDIDATE_ROUTES.base}/cv/ready`,
  cvReadyForOffer: (offerId: string) =>
    `${CANDIDATE_ROUTES.base}/cv/ready?offer=${encodeURIComponent(offerId)}`,
  cvImport: `${CANDIDATE_ROUTES.base}/cv/import`,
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
  /** UC-096 : chercher des offres, depuis un CV adapté ou le CV global. */
  findOffers: (tailoredCvId?: string | null) =>
    `${CANDIDATE_ROUTES.base}/offers/search${
      tailoredCvId ? `?cv=${encodeURIComponent(tailoredCvId)}` : ""
    }`,
  jobSearch: (searchId: string) =>
    `${CANDIDATE_ROUTES.base}/offers/searches/${encodeURIComponent(searchId)}`,
  offer: (offerId: string) =>
    `${CANDIDATE_ROUTES.base}/offers/${encodeURIComponent(offerId)}`,
  /** UC-068 : répondre, avec la langue et la lettre déjà choisies sur l'offre. */
  offerQuestions: (
    offerId: string,
    choices: { language: string; letterTone?: string },
  ) =>
    `${CANDIDATE_ROUTES.base}/offers/${encodeURIComponent(offerId)}/questions?${new URLSearchParams(
      {
        lang: choices.language,
        ...(choices.letterTone ? { letter: choices.letterTone } : {}),
      },
    ).toString()}`,
  /** Postuler : sans CV choisi, l'écran le demande ; `null` : le CV global. */
  apply: (offerId: string, tailoredCvId?: string | null) =>
    `${CANDIDATE_ROUTES.base}/offers/${encodeURIComponent(offerId)}/apply${
      tailoredCvId === undefined
        ? ""
        : `?cv=${encodeURIComponent(tailoredCvId ?? GLOBAL_CV_CHOICE)}`
    }`,
  /** UC-114 : une étape du parcours pour postuler. */
  applyStep: (offerId: string, tailoredCvId: string | null, step: string) =>
    `${CANDIDATE_ROUTES.base}/offers/${encodeURIComponent(offerId)}/apply?${new URLSearchParams(
      { cv: tailoredCvId ?? GLOBAL_CV_CHOICE, step },
    ).toString()}`,
  applications: `${CANDIDATE_ROUTES.base}/applications`,
  application: (applicationId: string) =>
    `${CANDIDATE_ROUTES.base}/applications/${encodeURIComponent(applicationId)}`,
  applicationSent: (applicationId: string) =>
    `${CANDIDATE_ROUTES.base}/applications/${encodeURIComponent(applicationId)}/sent`,
  applicationFollowUp: (applicationId: string) =>
    `${CANDIDATE_ROUTES.base}/applications/${encodeURIComponent(applicationId)}/follow-up`,
  tailoredCv: (tailoredCvId: string) =>
    `${CANDIDATE_ROUTES.base}/cvs/tailored/${encodeURIComponent(tailoredCvId)}`,
  tailoredCvChanges: (tailoredCvId: string, group?: string) =>
    `${CANDIDATE_ROUTES.base}/cvs/tailored/${encodeURIComponent(tailoredCvId)}/changes${
      group ? `?part=${encodeURIComponent(group)}` : ""
    }`,
  tailoredCvEdit: (tailoredCvId: string) =>
    `${CANDIDATE_ROUTES.base}/cvs/tailored/${encodeURIComponent(tailoredCvId)}/edit`,
  tailoredCvLetter: (tailoredCvId: string) =>
    `${CANDIDATE_ROUTES.base}/cvs/tailored/${encodeURIComponent(tailoredCvId)}/letter`,
  credits: `${CANDIDATE_ROUTES.base}/credits`,
  referral: `${CANDIDATE_ROUTES.base}/referral`,
  alerts: `${CANDIDATE_ROUTES.base}/alerts`,
  /** UC-103 : une nouvelle alerte, préremplie par la recherche en cours. */
  newAlert: (search?: { job: string; town: string }) =>
    `${CANDIDATE_ROUTES.base}/alerts/new${
      search ? `?${new URLSearchParams(search).toString()}` : ""
    }`,
  alert: (alertId: string) =>
    `${CANDIDATE_ROUTES.base}/alerts/${encodeURIComponent(alertId)}`,
  profile: `${CANDIDATE_ROUTES.base}/profile`,
  payPack: (packId: string) =>
    `${CANDIDATE_ROUTES.base}/credits/pay/${encodeURIComponent(packId)}`,
  payment: (paymentId: string) =>
    `${CANDIDATE_ROUTES.base}/credits/payments/${encodeURIComponent(paymentId)}`,
} as const;
