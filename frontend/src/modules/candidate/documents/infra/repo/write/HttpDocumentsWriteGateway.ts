import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { DocumentsWriteGateway } from "../../../gateway/write/DocumentsWriteGateway";
import type { ChooseCvPhotoCommand } from "../../../usecases/choose-cv-photo/ChooseCvPhotoCommand";
import type { DownloadCvDocumentCommand } from "../../../usecases/download-cv-document/DownloadCvDocumentCommand";
import type { DownloadCvDocumentResponse } from "../../../usecases/download-cv-document/DownloadCvDocumentResponse";
import type { DownloadMyDataResponse } from "../../../usecases/download-my-data/DownloadMyDataResponse";
import type { RequestPhotoRetouchCommand } from "../../../usecases/request-photo-retouch/RequestPhotoRetouchCommand";
import type { RequestPhotoRetouchResponse } from "../../../usecases/request-photo-retouch/RequestPhotoRetouchResponse";
import type { SaveCvLayoutCommand } from "../../../usecases/save-cv-layout/SaveCvLayoutCommand";
import type { CvStyle } from "../../../models/CvStyle";
import type { SaveCvStyleCommand } from "../../../usecases/save-cv-style/SaveCvStyleCommand";
import type { UploadCvPhotoCommand } from "../../../usecases/upload-cv-photo/UploadCvPhotoCommand";
import { documentsApiRoutes } from "../api-routes/documents-api-routes";
import type {
  ChooseCvPhotoApiRequest,
  RequestPhotoRetouchApiDto,
  RequestPhotoRetouchApiRequest,
  SaveCvLayoutApiRequest,
  SaveCvStyleApiDto,
  SaveCvStyleApiRequest,
} from "../factory/DocumentsFactory";
import { DocumentsFactory } from "../factory/DocumentsFactory";

export class HttpDocumentsWriteGateway
  extends HttpProvider
  implements DocumentsWriteGateway
{
  async uploadCvPhoto(command: UploadCvPhotoCommand): Promise<void> {
    const data = new FormData();
    data.append("photo", command.photo, "photo.jpg");
    await this.putFileWithResult<unknown>({
      url: documentsApiRoutes.myCvPhoto,
      data,
    });
  }

  async deleteCvPhoto(): Promise<void> {
    await this.deleteWithResult({ url: documentsApiRoutes.myCvPhoto });
  }

  async chooseCvPhoto(command: ChooseCvPhotoCommand): Promise<void> {
    await this.putWithResult<unknown, ChooseCvPhotoApiRequest>({
      url: documentsApiRoutes.myCvPhotoChoice,
      command: { retouched: command.retouched },
    });
  }

  async requestPhotoRetouch(
    command: RequestPhotoRetouchCommand,
  ): Promise<RequestPhotoRetouchResponse> {
    const body = await this.postWithResult<
      RequestPhotoRetouchApiDto,
      RequestPhotoRetouchApiRequest
    >({
      url: documentsApiRoutes.myCvPhotoRetouches,
      command: { attire: command.attire },
      idempotencyKey: command.idempotencyKey,
    });
    return { jobId: body.jobId };
  }

  async saveCvLayout(command: SaveCvLayoutCommand): Promise<void> {
    await this.putWithResult<unknown, SaveCvLayoutApiRequest>({
      url: documentsApiRoutes.myCvLayout,
      command,
    });
  }

  async saveCvStyle(command: SaveCvStyleCommand): Promise<CvStyle> {
    const dto = await this.putWithResult<
      SaveCvStyleApiDto,
      SaveCvStyleApiRequest
    >({
      url: documentsApiRoutes.myCvStyle,
      command: DocumentsFactory.toStyleApi(command),
    });
    return DocumentsFactory.styleFromApi(dto);
  }

  async downloadCvDocument(
    command: DownloadCvDocumentCommand,
  ): Promise<DownloadCvDocumentResponse> {
    const { kind, tailoredCvId, ...options } = command;
    const blob = await this.download(
      documentsApiRoutes.myCvDocument(kind, options, tailoredCvId),
    );
    return { url: URL.createObjectURL(blob) };
  }

  async downloadMyData(): Promise<DownloadMyDataResponse> {
    const blob = await this.download(documentsApiRoutes.myData);
    return { url: URL.createObjectURL(blob) };
  }
}
