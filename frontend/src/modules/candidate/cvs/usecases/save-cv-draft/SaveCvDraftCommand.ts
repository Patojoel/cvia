import type { CvDocument } from "../../models/CvDocument";
import type { FirstCvStep } from "../../models/firstCvFlow";

/** UC-038 R3 : les réponses et l'étape atteinte, gardées à chaque réponse. */
export interface SaveCvDraftCommand {
  document: CvDocument;
  step: FirstCvStep;
}
