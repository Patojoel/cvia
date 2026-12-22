/** Routes de l'API du module CV (relatives à `VITE_API_BASE_URL`). */
export const cvsApiRoutes = {
  myCv: "me/cv",
  myCvDraft: "me/cv/draft",
  completeDraft: "me/cv/draft/complete",
  rewrites: "me/cv/rewrites",
  transcriptions: "me/cv/transcriptions",
  imports: "me/cv/imports",
  myImport: (importId: string) =>
    `me/cv/imports/${encodeURIComponent(importId)}`,
  confirmImport: (importId: string) =>
    `me/cv/imports/${encodeURIComponent(importId)}/confirm`,
  improvements: "me/cv/improvements",
  myImprovement: (improvementId: string) =>
    `me/cv/improvements/${encodeURIComponent(improvementId)}`,
  myAiJob: (jobId: string) => `me/ai-jobs/${encodeURIComponent(jobId)}`,
} as const;
