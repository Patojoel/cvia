import type { DocumentsReadGateway } from "../../gateway/read/DocumentsReadGateway";
import type { CvLayout, CvRenderOptions } from "../../models/CvLayout";
import type { CvPhoto, CvPhotoVariant } from "../../models/CvPhoto";
import { DEFAULT_CV_STYLE, type CvStyle } from "../../models/CvStyle";

export const LAYOUT: CvLayout = {
  template: "classic",
  format: "africa_fr",
  showPhoto: true,
  templates: ["classic", "modern", "compact", "elegant"],
  formats: ["africa_fr", "africa_en", "france", "canada", "usa"],
  suggestedFormat: "africa_fr",
  isSaved: false,
};

/** Fake écrit à la main : réponses réglables, appels comptés. */
export class FakeDocumentsReadGateway implements DocumentsReadGateway {
  layout: CvLayout = LAYOUT;
  photo: CvPhoto | null = null;
  style: CvStyle = DEFAULT_CV_STYLE;
  calls = {
    layout: 0,
    style: 0,
    photo: 0,
    images: [] as CvPhotoVariant[],
    previews: [] as CvRenderOptions[],
  };

  async getMyCvLayout(): Promise<CvLayout> {
    this.calls.layout += 1;
    return this.layout;
  }

  async getMyCvStyle(): Promise<CvStyle> {
    this.calls.style += 1;
    return this.style;
  }

  async getMyCvPhoto(): Promise<CvPhoto | null> {
    this.calls.photo += 1;
    return this.photo;
  }

  async getMyCvPhotoImage(variant: CvPhotoVariant): Promise<string> {
    this.calls.images.push(variant);
    return `blob:photo-${variant}`;
  }

  async getMyCvPreview(options: CvRenderOptions): Promise<string> {
    this.calls.previews.push(options);
    return `blob:preview-${options.template}`;
  }
}
