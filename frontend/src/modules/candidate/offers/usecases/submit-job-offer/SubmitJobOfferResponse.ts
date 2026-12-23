/** L'offre en lecture ; `jobId` vide quand un lien déjà lu est réutilisé (prête tout de suite). */
export interface SubmitJobOfferResponse {
  offerId: string;
  jobId: string | null;
}
