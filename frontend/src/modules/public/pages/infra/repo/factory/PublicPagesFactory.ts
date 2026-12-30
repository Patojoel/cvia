import { API_BASE_URL } from "@/app/config/env";
import {
  CV_FORMATS,
  CV_TEMPLATES,
} from "@/modules/candidate/documents/models/CvLayout";
import {
  CV_FONTS,
  CV_PHOTO_SHAPES,
  CV_SPACINGS,
  CV_TEXT_SIZES,
  DEFAULT_CV_STYLE,
  normalizeColor,
  oneOf,
} from "@/modules/candidate/documents/models/CvStyle";
import type { components } from "@/shared/api/openapi";

import type { PublicPage } from "../../../models/PublicPage";
import { publicPagesApiRoutes } from "../api-routes/public-pages-api-routes";

export type PublicPageApiDto = components["schemas"]["PublicPageReadModel"];

const absolute = (path: string) =>
  `${API_BASE_URL.replace(/\/+$/, "")}/${path}`;
const color = (value: string | null | undefined) =>
  value ? normalizeColor(value) : null;

/** Toutes les conversions du module. */
export const PublicPagesFactory = {
  /** `null` : un type de page que cette version ne connaît pas. */
  fromApi: (dto: PublicPageApiDto, token: string): PublicPage | null => {
    const common = {
      language: dto.language === "en" ? ("en" as const) : ("fr" as const),
      photoUrl: dto.hasPhoto
        ? absolute(publicPagesApiRoutes.photo(token))
        : null,
    };
    if (dto.kind === "cv") {
      const { document, template, format, style } = dto.cv;
      return {
        ...common,
        document: {
          ...document,
          referees: document.referees ?? [],
          links: (document.links ?? []).map(({ url, onCv }) => ({
            url,
            onCv: onCv ?? true,
          })),
        },
        template: CV_TEMPLATES.find((t) => t === template) ?? "classic",
        format: CV_FORMATS.find((f) => f === format) ?? "africa_fr",
        style: {
          font: oneOf(CV_FONTS, style.font) ?? DEFAULT_CV_STYLE.font,
          textSize:
            oneOf(CV_TEXT_SIZES, style.textSize) ?? DEFAULT_CV_STYLE.textSize,
          spacing:
            oneOf(CV_SPACINGS, style.spacing) ?? DEFAULT_CV_STYLE.spacing,
          photoShape:
            oneOf(CV_PHOTO_SHAPES, style.photoShape) ??
            DEFAULT_CV_STYLE.photoShape,
          accent: color(style.accent),
          textColor: color(style.textColor),
          background: color(style.background),
        },
        pdfUrl: absolute(publicPagesApiRoutes.document(token)),
      };
    }
    return null;
  },
};
