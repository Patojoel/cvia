import { HttpProvider } from "@/infrastructure/http/HttpProvider";
import HttpException from "@/shared/exceptions/HttpException";

import type { DocumentsReadGateway } from "../../../gateway/read/DocumentsReadGateway";
import type { CvLayout, CvRenderOptions } from "../../../models/CvLayout";
import type { CvPhoto, CvPhotoVariant } from "../../../models/CvPhoto";
import type { CvStyle } from "../../../models/CvStyle";
import { documentsApiRoutes } from "../api-routes/documents-api-routes";
import {
  DocumentsFactory,
  type CvLayoutApiDto,
  type CvPhotoApiDto,
  type CvStyleApiDto,
} from "../factory/DocumentsFactory";

export class HttpDocumentsReadGateway
  extends HttpProvider
  implements DocumentsReadGateway
{
  async getMyCvLayout(signal?: AbortSignal): Promise<CvLayout> {
    const dto = await this.getWithResult<CvLayoutApiDto>({
      url: documentsApiRoutes.myCvLayout,
      signal,
    });
    return DocumentsFactory.layoutFromApi(dto);
  }

  async getMyCvStyle(signal?: AbortSignal): Promise<CvStyle> {
    const dto = await this.getWithResult<CvStyleApiDto>({
      url: documentsApiRoutes.myCvStyle,
      signal,
    });
    return DocumentsFactory.styleFromApi(dto);
  }

  async getMyCvPhoto(signal?: AbortSignal): Promise<CvPhoto | null> {
    try {
      const dto = await this.getWithResult<CvPhotoApiDto>({
        url: documentsApiRoutes.myCvPhoto,
        signal,
      });
      return DocumentsFactory.photoFromApi(dto);
    } catch (error: unknown) {
      // Pas encore de photo : une donnée, pas une erreur à afficher.
      if (error instanceof HttpException && error.code === "CV_PHOTO_NOT_FOUND")
        return null;
      throw error;
    }
  }

  async getMyCvPhotoImage(
    variant: CvPhotoVariant,
    signal?: AbortSignal,
  ): Promise<string> {
    const blob = await this.download(
      documentsApiRoutes.myCvPhotoImage(variant),
      signal,
    );
    return URL.createObjectURL(blob);
  }

  async getMyCvPreview(
    options: CvRenderOptions & { tailoredCvId?: string },
    signal?: AbortSignal,
  ): Promise<string> {
    const { tailoredCvId, ...render } = options;
    const blob = await this.download(
      documentsApiRoutes.myCvPreview(render, tailoredCvId),
      signal,
    );
    return URL.createObjectURL(blob);
  }
}
