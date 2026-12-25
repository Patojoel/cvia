/** UC-095 : `jobId` nul : le score est déjà là. */
export interface RequestGlobalCvScoreResponse {
  globalCvId: string;
  jobId: string | null;
}
