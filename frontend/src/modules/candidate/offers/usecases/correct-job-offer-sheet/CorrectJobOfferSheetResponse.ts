import type { JobOfferSheet } from "../../models/JobOffer";

/** La fiche telle qu'enregistrée (nettoyée) et la nouvelle version. */
export interface CorrectJobOfferSheetResponse {
  offerId: string;
  version: number;
  sheet: JobOfferSheet;
}
