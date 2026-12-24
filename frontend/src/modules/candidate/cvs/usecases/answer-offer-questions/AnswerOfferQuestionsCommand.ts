import type { OfferAnswer } from "../../models/OfferComparison";

/** UC-068 R4 : chaque réponse porte la phrase que le candidat a lue avant de confirmer. */
export interface AnswerOfferQuestionsCommand {
  offerId: string;
  answers: (OfferAnswer & { statement: string })[];
}
