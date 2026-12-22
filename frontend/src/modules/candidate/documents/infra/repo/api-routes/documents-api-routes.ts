import type { CvFileKind, CvRenderOptions } from "../../../models/CvLayout";
import type { CvPhotoVariant } from "../../../models/CvPhoto";

const render = (options: CvRenderOptions): string =>
  new URLSearchParams({
    template: options.template,
    format: options.format,
    showPhoto: String(options.showPhoto),
    language: options.language,
  }).toString();

/** URL relatives à `VITE_API_BASE_URL`. */
export const documentsApiRoutes = {
  myCvLayout: "me/cv/layout",
  myCvStyle: "me/cv/style",
  myCvPhoto: "me/cv/photo",
  myCvPhotoImage: (variant: CvPhotoVariant) => `me/cv/photo/${variant}`,
  myCvPhotoChoice: "me/cv/photo/choice",
  myCvPhotoRetouches: "me/cv/photo/retouches",
  myCvPreview: (options: CvRenderOptions) => `me/cv/preview?${render(options)}`,
  myCvDocument: (kind: CvFileKind, options: CvRenderOptions) =>
    `me/cv/document.${kind}?${render(options)}`,
} as const;
