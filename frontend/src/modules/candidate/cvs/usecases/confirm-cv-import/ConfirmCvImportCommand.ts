import type { CvDocument } from "../../models/CvDocument";

/** UC-034 R9 : l'import vérifié devient le CV global (gratuit). */
export interface ConfirmCvImportCommand {
  importId: string;
  document: CvDocument;
}
