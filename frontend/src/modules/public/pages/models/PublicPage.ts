import type { CvDocument } from "@/modules/candidate/cvs/models/CvDocument";
import type {
  CvFormat,
  CvTemplate,
} from "@/modules/candidate/documents/models/CvLayout";
import type { CvStyle } from "@/modules/candidate/documents/models/CvStyle";
import type { ErrorKind } from "@/shared/errors/getErrorState";

/** UC-100 : le CV que voit un visiteur, dans la langue du CV. */
export interface PublicPage {
  language: "fr" | "en";
  /** `null` : pas de photo. */
  photoUrl: string | null;
  document: CvDocument;
  template: CvTemplate;
  format: CvFormat;
  style: CvStyle;
  pdfUrl: string;
}

/**
 * R4 : lien fermé, adresse inconnue ou compte fermé se disent pareil. Les autres
 * pannes (réseau, trop de demandes) se réessaient.
 */
export const isPageGone = (error: { kind?: string } | undefined): boolean =>
  (
    [
      "notFound",
      "unauthorized",
      "forbidden",
      "validation",
    ] satisfies ErrorKind[]
  )
    .map(String)
    .includes(error?.kind ?? "");
