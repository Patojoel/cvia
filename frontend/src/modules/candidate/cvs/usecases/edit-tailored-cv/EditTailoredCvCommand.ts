import type { CvDocument } from "../../models/CvDocument";

/** UC-064 : le CV adapté modifié et la version lue. */
export interface EditTailoredCvCommand {
  tailoredCvId: string;
  version: number;
  document: CvDocument;
}
