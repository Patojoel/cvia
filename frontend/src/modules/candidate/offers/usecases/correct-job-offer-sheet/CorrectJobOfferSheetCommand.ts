import type { JobOfferSheet } from "../../models/JobOffer";

/** UC-053 : la fiche corrigée, avec la version lue (conflit si elle a changé). */
export interface CorrectJobOfferSheetCommand {
  offerId: string;
  version: number;
  sheet: JobOfferSheet;
}
