import type { CvDocument } from "../../models/CvDocument";
import type { GuidedStep } from "../../models/guidedFlow";

/** UC-031 R2 : les réponses et la question atteinte, gardées à chaque réponse. */
export interface SaveCvDraftCommand {
  document: CvDocument;
  step: GuidedStep;
}
