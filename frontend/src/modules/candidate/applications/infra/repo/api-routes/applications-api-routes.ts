const one = (applicationId: string) =>
  `me/applications/${encodeURIComponent(applicationId)}`;

/** Routes de l'API des candidatures (relatives à `VITE_API_BASE_URL`). */
export const applicationsApiRoutes = {
  offers: "me/offers",
  offer: (offerId: string) => `me/offers/${encodeURIComponent(offerId)}`,
  mine: "me/applications",
  one,
  followUps: (applicationId: string) => `${one(applicationId)}/follow-ups`,
  followUpDraft: (applicationId: string) =>
    `${one(applicationId)}/follow-up-draft`,
  steps: (applicationId: string) => `${one(applicationId)}/steps`,
  note: (applicationId: string) => `${one(applicationId)}/note`,
  writtenMessages: (offerId: string) =>
    `me/job-offers/${encodeURIComponent(offerId)}/written-messages`,
  writtenMessage: (messageId: string) =>
    `me/written-messages/${encodeURIComponent(messageId)}`,
  draft: (offerId: string, tailoredCvId: string | null) =>
    `me/job-offers/${encodeURIComponent(offerId)}/application-draft${
      tailoredCvId ? `?tailoredCvId=${encodeURIComponent(tailoredCvId)}` : ""
    }`,
} as const;
