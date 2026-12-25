import type { CvFileKind, CvRenderOptions } from "../../../models/CvLayout";
import type { CvPhotoVariant } from "../../../models/CvPhoto";

const render = (options: CvRenderOptions): string =>
  new URLSearchParams({
    template: options.template,
    format: options.format,
    showPhoto: String(options.showPhoto),
    language: options.language,
  }).toString();

/** Le CV global, ou un CV adapté (UC-060 R8) mis en page de la même façon. */
const owner = (tailoredCvId?: string): string =>
  tailoredCvId
    ? `me/tailored-cvs/${encodeURIComponent(tailoredCvId)}`
    : "me/cv";

/** URL relatives à `VITE_API_BASE_URL`. */
export const documentsApiRoutes = {
  myData: "me/data-export",
  myCvLayout: "me/cv/layout",
  myCvStyle: "me/cv/style",
  myCvPhoto: "me/cv/photo",
  myCvPhotoImage: (variant: CvPhotoVariant) => `me/cv/photo/${variant}`,
  myCvPhotoChoice: "me/cv/photo/choice",
  myCvPhotoRetouches: "me/cv/photo/retouches",
  myCvPreview: (options: CvRenderOptions, tailoredCvId?: string) =>
    `${owner(tailoredCvId)}/preview?${render(options)}`,
  myCvDocument: (
    kind: CvFileKind,
    options: CvRenderOptions,
    tailoredCvId?: string,
  ) => `${owner(tailoredCvId)}/document.${kind}?${render(options)}`,
} as const;
