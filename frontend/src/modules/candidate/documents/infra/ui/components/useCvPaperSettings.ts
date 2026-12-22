import { useI18n } from "@/lib/i18n/hooks/useI18n";

import {
  defaultCvLanguage,
  type CvRenderOptions,
} from "../../../models/CvLayout";
import { photoVersion } from "../../../models/CvPhoto";
import { DEFAULT_CV_STYLE } from "../../../models/CvStyle";
import {
  useGetMyCvLayoutQuery,
  useGetMyCvPhotoQuery,
  useGetMyCvStyleQuery,
} from "../../api/documentsApi";

/**
 * La mise en page mémorisée et la photo, pour dessiner l'aperçu du CV
 * (`CvPaper`). Titres dans la langue de l'application par défaut (R6).
 */
export function useCvPaperSettings() {
  const { language } = useI18n();
  const layoutQuery = useGetMyCvLayoutQuery();
  const photoQuery = useGetMyCvPhotoQuery();
  const styleQuery = useGetMyCvStyleQuery();
  const layout = layoutQuery.data;
  const photo = photoQuery.data ?? null;

  const options: CvRenderOptions | null = layout
    ? {
        template: layout.template,
        format: layout.format,
        showPhoto: layout.showPhoto,
        language: defaultCvLanguage(language),
      }
    : null;

  return {
    options,
    layout,
    /** UC-048 : l'apparence choisie (celle des modèles tant qu'elle se lit). */
    style: styleQuery.data ?? DEFAULT_CV_STYLE,
    photo,
    photoVersion: photo ? photoVersion(photo) : null,
  };
}

export type CvPaperSettings = ReturnType<typeof useCvPaperSettings>;
