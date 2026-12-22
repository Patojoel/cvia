import type { components } from "@/shared/api/openapi";

import {
  CV_FORMATS,
  CV_TEMPLATES,
  type CvFormat,
  type CvLayout,
  type CvTemplate,
} from "../../../models/CvLayout";
import type { CvPhoto } from "../../../models/CvPhoto";
import {
  CV_FONTS,
  CV_PHOTO_SHAPES,
  CV_SPACINGS,
  CV_TEXT_SIZES,
  DEFAULT_CV_STYLE,
  normalizeColor,
  oneOf,
  type CvStyle,
} from "../../../models/CvStyle";

type Schemas = components["schemas"];
export type CvLayoutApiDto = Schemas["CvLayoutReadModel"];
export type CvPhotoApiDto = Schemas["CvPhotoReadModel"];
export type SaveCvLayoutApiRequest = Schemas["SaveCvLayoutRequest"];
export type ChooseCvPhotoApiRequest = Schemas["ChooseCvPhotoRequest"];
export type RequestPhotoRetouchApiRequest =
  Schemas["RequestPhotoRetouchRequest"];
export type RequestPhotoRetouchApiDto = Schemas["RequestPhotoRetouchResponse"];
export type CvStyleApiDto = Schemas["CvStyleReadModel"];
export type SaveCvStyleApiRequest = Schemas["SaveCvStyleRequest"];
export type SaveCvStyleApiDto = Schemas["SaveCvStyleResponse"];

const color = (value: string | null | undefined) =>
  value ? normalizeColor(value) : null;

const asTemplate = (value: string): CvTemplate | null =>
  CV_TEMPLATES.find((t) => t === value) ?? null;
const asFormat = (value: string): CvFormat | null =>
  CV_FORMATS.find((f) => f === value) ?? null;

/** Toutes les conversions du module (CLAUDE.md : la Factory est le seul endroit). */
export const DocumentsFactory = {
  /** Un modèle ou un format inconnu de ce front est ignoré (jamais d'exception). */
  layoutFromApi: (dto: CvLayoutApiDto): CvLayout => {
    const templates = dto.templates
      .map(asTemplate)
      .filter((t): t is CvTemplate => t !== null);
    const formats = dto.formats
      .map(asFormat)
      .filter((f): f is CvFormat => f !== null);
    const suggested = asFormat(dto.suggestedFormat) ?? "africa_fr";
    return {
      template: asTemplate(dto.template) ?? templates[0] ?? "classic",
      format: asFormat(dto.format) ?? suggested,
      showPhoto: dto.showPhoto,
      templates: templates.length > 0 ? templates : [...CV_TEMPLATES],
      formats: formats.length > 0 ? formats : [...CV_FORMATS],
      suggestedFormat: suggested,
      isSaved: dto.isSaved,
    };
  },

  /** Une valeur inconnue de ce front reprend le réglage des modèles. */
  styleFromApi: (dto: CvStyleApiDto | SaveCvStyleApiDto): CvStyle => ({
    font: oneOf(CV_FONTS, dto.font) ?? DEFAULT_CV_STYLE.font,
    textSize: oneOf(CV_TEXT_SIZES, dto.textSize) ?? DEFAULT_CV_STYLE.textSize,
    spacing: oneOf(CV_SPACINGS, dto.spacing) ?? DEFAULT_CV_STYLE.spacing,
    photoShape:
      oneOf(CV_PHOTO_SHAPES, dto.photoShape) ?? DEFAULT_CV_STYLE.photoShape,
    accent: color(dto.accent),
    textColor: color(dto.textColor),
    background: color(dto.background),
  }),

  toStyleApi: (style: CvStyle): SaveCvStyleApiRequest => ({ ...style }),

  photoFromApi: (dto: CvPhotoApiDto): CvPhoto => ({
    uploadedAt: dto.uploadedAt,
    hasRetouch: dto.hasRetouch,
    usesRetouched: dto.usesRetouched,
  }),
};
