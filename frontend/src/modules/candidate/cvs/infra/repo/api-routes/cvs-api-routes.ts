/** Routes de l'API du module CV (relatives à `VITE_API_BASE_URL`). */
export const cvsApiRoutes = {
  myCv: "me/cv",
  myCvScore: "me/cv/score",
  myCvDraft: "me/cv/draft",
  myCvChoices: (language: string) =>
    `me/cv/choices?language=${encodeURIComponent(language)}`,
  jobChoices: "me/cv/choices/job",
  rewrites: "me/cv/rewrites",
  transcriptions: "me/cv/transcriptions",
  imports: "me/cv/imports",
  myImport: (importId: string) =>
    `me/cv/imports/${encodeURIComponent(importId)}`,
  improvements: "me/cv/improvements",
  myImprovement: (improvementId: string) =>
    `me/cv/improvements/${encodeURIComponent(improvementId)}`,
  cvTranslations: "me/cv-translations",
  tailoredCvs: "me/tailored-cvs",
  myTailoredCv: (id: string) => `me/tailored-cvs/${encodeURIComponent(id)}`,
  myTailoredCvTitle: (id: string) =>
    `me/tailored-cvs/${encodeURIComponent(id)}/title`,
  myTailoredCvCopies: (id: string) =>
    `me/tailored-cvs/${encodeURIComponent(id)}/copies`,
  myTailoredCvScore: (id: string) =>
    `me/tailored-cvs/${encodeURIComponent(id)}/score`,
  tailoredCvUpdates: "me/tailored-cvs/updates",
  myTailoredCvDocument: (id: string) =>
    `me/tailored-cvs/${encodeURIComponent(id)}/document`,
  myTailoredCvVersions: (id: string) =>
    `me/tailored-cvs/${encodeURIComponent(id)}/versions`,
  restoreTailoredCvVersion: (id: string, versionId: string) =>
    `me/tailored-cvs/${encodeURIComponent(id)}/versions/${encodeURIComponent(versionId)}/restore`,
  myCoverLetter: (id: string) =>
    `me/tailored-cvs/${encodeURIComponent(id)}/letter`,
  myCoverLetterVersions: (id: string) =>
    `me/tailored-cvs/${encodeURIComponent(id)}/letter/versions`,
  restoreCoverLetterVersion: (id: string, versionId: string) =>
    `me/tailored-cvs/${encodeURIComponent(id)}/letter/versions/${encodeURIComponent(versionId)}/restore`,
  myCoverLetterDocument: (id: string, kind: "pdf" | "docx") =>
    `me/tailored-cvs/${encodeURIComponent(id)}/letter/document.${kind}`,
  offerComparison: (offerId: string) =>
    `me/job-offers/${encodeURIComponent(offerId)}/comparison`,
  offerAnswers: (offerId: string) =>
    `me/job-offers/${encodeURIComponent(offerId)}/answers`,
  myAiJob: (jobId: string) => `me/ai-jobs/${encodeURIComponent(jobId)}`,
} as const;
