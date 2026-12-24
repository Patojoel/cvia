/** UC-068 : comparer l'offre au CV global ; `language` : celle des questions. */
export interface RequestOfferComparisonCommand {
  offerId: string;
  language: "fr" | "en";
}
