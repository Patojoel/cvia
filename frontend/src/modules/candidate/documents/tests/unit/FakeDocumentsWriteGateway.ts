import type { DocumentsWriteGateway } from "../../gateway/write/DocumentsWriteGateway";
import type { ChooseCvPhotoCommand } from "../../usecases/choose-cv-photo/ChooseCvPhotoCommand";
import type { DownloadCvDocumentCommand } from "../../usecases/download-cv-document/DownloadCvDocumentCommand";
import type { DownloadMyDataResponse } from "../../usecases/download-my-data/DownloadMyDataResponse";
import type { DownloadCvDocumentResponse } from "../../usecases/download-cv-document/DownloadCvDocumentResponse";
import type { RequestPhotoRetouchCommand } from "../../usecases/request-photo-retouch/RequestPhotoRetouchCommand";
import type { RequestPhotoRetouchResponse } from "../../usecases/request-photo-retouch/RequestPhotoRetouchResponse";
import type { SaveCvLayoutCommand } from "../../usecases/save-cv-layout/SaveCvLayoutCommand";
import type { CvStyle } from "../../models/CvStyle";
import type { SaveCvStyleCommand } from "../../usecases/save-cv-style/SaveCvStyleCommand";
import type { UploadCvPhotoCommand } from "../../usecases/upload-cv-photo/UploadCvPhotoCommand";

/** Fake écrit à la main : garde les commandes reçues, réponses réglables. */
export class FakeDocumentsWriteGateway implements DocumentsWriteGateway {
  uploads: UploadCvPhotoCommand[] = [];
  deletions = 0;
  choices: ChooseCvPhotoCommand[] = [];
  retouches: RequestPhotoRetouchCommand[] = [];
  layouts: SaveCvLayoutCommand[] = [];
  styles: SaveCvStyleCommand[] = [];
  downloads: DownloadCvDocumentCommand[] = [];

  retouchAnswer: () => Promise<RequestPhotoRetouchResponse> = async () => ({
    jobId: "job-retouch-1",
  });

  async uploadCvPhoto(command: UploadCvPhotoCommand): Promise<void> {
    this.uploads.push(command);
  }

  async deleteCvPhoto(): Promise<void> {
    this.deletions += 1;
  }

  async chooseCvPhoto(command: ChooseCvPhotoCommand): Promise<void> {
    this.choices.push(command);
  }

  async requestPhotoRetouch(
    command: RequestPhotoRetouchCommand,
  ): Promise<RequestPhotoRetouchResponse> {
    this.retouches.push(command);
    return this.retouchAnswer();
  }

  async saveCvLayout(command: SaveCvLayoutCommand): Promise<void> {
    this.layouts.push(command);
  }

  async saveCvStyle(command: SaveCvStyleCommand): Promise<CvStyle> {
    this.styles.push(command);
    return command;
  }

  async downloadCvDocument(
    command: DownloadCvDocumentCommand,
  ): Promise<DownloadCvDocumentResponse> {
    this.downloads.push(command);
    return { url: `blob:${command.kind}` };
  }

  dataDownloads = 0;

  async downloadMyData(): Promise<DownloadMyDataResponse> {
    this.dataDownloads += 1;
    return { url: "blob:data" };
  }
}
