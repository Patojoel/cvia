import type {
  CvDocument,
  CvIdentity,
} from "@/modules/candidate/cvs/models/CvDocument";
import type {
  CvFormat,
  CvTemplate,
} from "@/modules/candidate/documents/models/CvLayout";
import type { CvStyle } from "@/modules/candidate/documents/models/CvStyle";
import type {
  PortfolioProject,
  PortfolioTemplate,
} from "@/modules/candidate/portfolio/models/Portfolio";
import type { ErrorKind } from "@/shared/errors/getErrorState";

/** UC-100 : ce que voit un visiteur, dans la langue du CV. */
interface PublicPageBase {
  language: "fr" | "en";
  /** `null` : pas de photo. */
  photoUrl: string | null;
}

export interface PublicCvPage extends PublicPageBase {
  kind: "cv";
  document: CvDocument;
  template: CvTemplate;
  format: CvFormat;
  style: CvStyle;
  pdfUrl: string;
}

export interface PublicPortfolioPage extends PublicPageBase {
  kind: "portfolio";
  template: PortfolioTemplate;
  identity: Pick<
    CvIdentity,
    "fullName" | "headline" | "city" | "email" | "phone"
  >;
  intro: string;
  skills: string[];
  projects: PortfolioProject[];
}

export type PublicPage = PublicCvPage | PublicPortfolioPage;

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
