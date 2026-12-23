import type { CvLayout, CvRenderOptions } from "../../models/CvLayout";
import type { CvPhoto, CvPhotoVariant } from "../../models/CvPhoto";
import type { CvStyle } from "../../models/CvStyle";

/** Port de lecture de la mise en page du CV : `HttpDocumentsReadGateway`, ou un fake en test. */
export interface DocumentsReadGateway {
  /** UC-041, UC-045 : sans choix enregistré, celui proposé d'après le pays. */
  getMyCvLayout(signal?: AbortSignal): Promise<CvLayout>;
  /** UC-048 : sans choix enregistré, les réglages des modèles. */
  getMyCvStyle(signal?: AbortSignal): Promise<CvStyle>;
  /** UC-040 : `null` tant qu'aucune photo n'est envoyée. */
  getMyCvPhoto(signal?: AbortSignal): Promise<CvPhoto | null>;
  /** Une image de la photo, en adresse locale (`blob:`). */
  getMyCvPhotoImage(
    variant: CvPhotoVariant,
    signal?: AbortSignal,
  ): Promise<string>;
  /** UC-041 : l'aperçu de la première page, en adresse locale (`blob:`). */
  getMyCvPreview(
    options: CvRenderOptions & { tailoredCvId?: string },
    signal?: AbortSignal,
  ): Promise<string>;
}
