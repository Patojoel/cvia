import type { ChooseCvPhotoCommand } from "../../usecases/choose-cv-photo/ChooseCvPhotoCommand";
import type { DownloadCvDocumentCommand } from "../../usecases/download-cv-document/DownloadCvDocumentCommand";
import type { DownloadCvDocumentResponse } from "../../usecases/download-cv-document/DownloadCvDocumentResponse";
import type { DownloadMyDataResponse } from "../../usecases/download-my-data/DownloadMyDataResponse";
import type { RequestPhotoRetouchCommand } from "../../usecases/request-photo-retouch/RequestPhotoRetouchCommand";
import type { RequestPhotoRetouchResponse } from "../../usecases/request-photo-retouch/RequestPhotoRetouchResponse";
import type { SaveCvLayoutCommand } from "../../usecases/save-cv-layout/SaveCvLayoutCommand";
import type { CvStyle } from "../../models/CvStyle";
import type { SaveCvStyleCommand } from "../../usecases/save-cv-style/SaveCvStyleCommand";
import type { UploadCvPhotoCommand } from "../../usecases/upload-cv-photo/UploadCvPhotoCommand";

/** Port d'écriture de la mise en page du CV : `HttpDocumentsWriteGateway`, ou un fake en test. */
export interface DocumentsWriteGateway {
  uploadCvPhoto(command: UploadCvPhotoCommand): Promise<void>;
  deleteCvPhoto(): Promise<void>;
  chooseCvPhoto(command: ChooseCvPhotoCommand): Promise<void>;
  /** UC-046 : 3 crédits, `Idempotency-Key`. */
  requestPhotoRetouch(
    command: RequestPhotoRetouchCommand,
  ): Promise<RequestPhotoRetouchResponse>;
  saveCvLayout(command: SaveCvLayoutCommand): Promise<void>;
  /** UC-048 : gratuit ; une couleur illisible est refusée (422 CV_COLOR_UNREADABLE). */
  saveCvStyle(command: SaveCvStyleCommand): Promise<CvStyle>;
  /** UC-042, UC-043 : le fichier, gratuit ; rien n'est enregistré. */
  downloadCvDocument(
    command: DownloadCvDocumentCommand,
  ): Promise<DownloadCvDocumentResponse>;
  /** UC-107 : tout ce que le service garde sur le compte, 5 fois par heure au plus. */
  downloadMyData(): Promise<DownloadMyDataResponse>;
}
