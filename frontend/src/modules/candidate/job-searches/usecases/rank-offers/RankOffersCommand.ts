/** UC-121 R6 : relancer le tri selon le CV, gratuit. */
export interface RankOffersCommand {
  searchId: string;
  idempotencyKey: string;
}
