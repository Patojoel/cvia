import type { LanguageType } from "@/lib/i18n/type/LanguageType";

/** UC-041 : les modèles de mise en page ; ceux d'un pays sont réglés en base. */
export const CV_TEMPLATES = [
  "classic",
  "modern",
  "compact",
  "elegant",
] as const;
export type CvTemplate = (typeof CV_TEMPLATES)[number];

/** UC-045 : les formats, qui suivent les usages d'une région (ce qui s'affiche). */
export const CV_FORMATS = [
  "africa_fr",
  "africa_en",
  "france",
  "canada",
  "usa",
  "europass",
] as const;
export type CvFormat = (typeof CV_FORMATS)[number];

export type CvLanguage = "fr" | "en";
export type CvFileKind = "pdf" | "docx";

/** Le choix mémorisé (ou proposé d'après le pays) et ce que le pays propose. */
export interface CvLayout {
  template: CvTemplate;
  format: CvFormat;
  showPhoto: boolean;
  templates: CvTemplate[];
  formats: CvFormat[];
  suggestedFormat: CvFormat;
  isSaved: boolean;
}

/** Ce qui sert à mettre le CV en page : modèle, format, photo, langue des titres. */
export interface CvRenderOptions {
  template: CvTemplate;
  format: CvFormat;
  showPhoto: boolean;
  language: CvLanguage;
}

/** UC-045 R2 : au Canada et aux États-Unis, l'usage interdit la photo. */
export const formatAllowsPhoto = (format: CvFormat): boolean =>
  format !== "canada" && format !== "usa";

/** La photo apparaît-elle sur le CV ? Choix du candidat, usage du format, photo envoyée. */
export const photoShown = (
  layout: Pick<CvLayout, "format" | "showPhoto">,
  hasPhoto: boolean,
): boolean => hasPhoto && layout.showPhoto && formatAllowsPhoto(layout.format);

/** La langue des titres par défaut : celle de l'application (R6). */
export const defaultCvLanguage = (appLanguage: LanguageType): CvLanguage =>
  appLanguage === "En" ? "en" : "fr";

/**
 * Le nom du fichier, comme l'API le donne : « Awa Ngono » devient
 * « Awa_Ngono_CV.pdf » (lettres et chiffres sans accents, 4 mots au plus).
 */
export const cvFileName = (fullName: string, kind: CvFileKind): string => {
  const words = fullName
    .normalize("NFD")
    .replace(/\p{Mn}/gu, "")
    .replace(/[^A-Za-z0-9]/g, " ")
    .split(" ")
    .filter(Boolean)
    .slice(0, 4);
  return `${words.length === 0 ? "CV" : `${words.join("_")}_CV`}.${kind}`;
};
