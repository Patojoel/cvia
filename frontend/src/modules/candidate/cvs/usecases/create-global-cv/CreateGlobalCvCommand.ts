import type { CvDocument } from "../../models/CvDocument";

/** UC-038 : le premier CV, avec les réponses du candidat. Gratuit. `id` : UUID v7 du front. */
export interface CreateGlobalCvCommand {
  id: string;
  document: CvDocument;
}
