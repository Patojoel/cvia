import type { CvFormat, CvTemplate } from "../../models/CvLayout";

/** UC-041, UC-045 : le modèle, le format et la photo à mémoriser. Gratuit. */
export interface SaveCvLayoutCommand {
  template: CvTemplate;
  format: CvFormat;
  showPhoto: boolean;
}
