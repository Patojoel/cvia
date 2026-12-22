import type { CvDocument } from "../../models/CvDocument";

/** UC-036 : le CV modifié à la main et la version lue (R11). */
export interface EditGlobalCvCommand {
  document: CvDocument;
  version: number;
}
