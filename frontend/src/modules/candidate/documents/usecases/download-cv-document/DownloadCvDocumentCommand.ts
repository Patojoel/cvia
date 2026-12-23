import type { CvFileKind, CvRenderOptions } from "../../models/CvLayout";

/** UC-042, UC-043 : le CV global mis en page, en PDF ou en Word. Gratuit. */
export interface DownloadCvDocumentCommand extends CvRenderOptions {
  kind: CvFileKind;
  /** UC-060 R8 : un CV adapté prêt plutôt que le CV global. */
  tailoredCvId?: string;
}
