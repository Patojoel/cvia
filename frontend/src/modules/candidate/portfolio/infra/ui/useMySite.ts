import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyGlobalCvQuery } from "@/modules/candidate/cvs/infra/api/cvsApi";
import {
  useGetMyCvPhotoImageQuery,
  useGetMyCvPhotoQuery,
} from "@/modules/candidate/documents/infra/api/documentsApi";
import { defaultCvLanguage } from "@/modules/candidate/documents/models/CvLayout";
import { photoVersion } from "@/modules/candidate/documents/models/CvPhoto";

import { withExamples } from "../../models/examplePhotos";
import type { SiteLook } from "../../models/Portfolio";
import { previewSite } from "../../models/sitePreview";
import { useGetMyPortfolioQuery } from "../api/portfolioApi";
import { EXAMPLE_IMAGES } from "./exampleImages";

/**
 * Ce que les écrans du portfolio lisent : le portfolio, le CV global et la photo,
 * et l'aperçu qu'ils composent. Sans CV global, pas d'aperçu.
 */
export function useMySite() {
  // 1. Contexte
  const { language, formatMessage } = useI18n();

  // 4. Lectures
  const query = useGetMyPortfolioQuery();
  const cvQuery = useGetMyGlobalCvQuery();
  const photo = useGetMyCvPhotoQuery().data;
  const image = useGetMyCvPhotoImageQuery(
    { variant: "current", version: photo ? photoVersion(photo) : "" },
    { skip: !photo },
  );

  // 5. Dérivées
  const needsCv = cvQuery.error?.code === "GLOBAL_CV_NOT_FOUND";
  const portfolio = query.isError ? undefined : query.data;
  const globalCv = cvQuery.isError ? undefined : cvQuery.data;
  const siteLanguage = defaultCvLanguage(language);

  // 7. Contrat rendu aux écrans
  return {
    portfolio,
    globalCv,
    needsCv,
    jobTitle: globalCv?.document.identity.headline ?? "",
    language: siteLanguage,
    isLoading: query.isLoading || cvQuery.isLoading,
    isError: query.isError || (cvQuery.isError && !needsCv),
    error: query.error ?? cvQuery.error,
    isFetching: query.isFetching,
    retry: () => {
      void query.refetch();
      void cvQuery.refetch();
    },
    /** Le portfolio tel qu'il serait avec ces choix, avant de les enregistrer. */
    preview: (
      choices: {
        look?: Partial<SiteLook>;
        showsPhone?: boolean;
        /** UC-116 R3 : remplir un portfolio vide avec les photos d'exemple. */
        examples?: boolean;
      } = {},
    ) => {
      if (!portfolio || !globalCv) return null;
      const filled = choices.examples
        ? withExamples(portfolio.projects, EXAMPLE_IMAGES, [
            formatMessage({ id: "portfolio.example.1" }),
            formatMessage({ id: "portfolio.example.2" }),
            formatMessage({ id: "portfolio.example.3" }),
          ])
        : { projects: portfolio.projects, isExample: false };
      return {
        isExample: filled.isExample,
        site: previewSite({
          look: { ...portfolio, ...choices.look },
          headline: portfolio.headline,
          intro: portfolio.intro,
          projects: filled.projects,
          cv: globalCv.document,
          language: siteLanguage,
          photoUrl: photo ? (image.data ?? null) : null,
          showsPhone: choices.showsPhone ?? portfolio.site?.showsPhone ?? false,
          origin: {
            host: window.location.host,
            address: portfolio.site?.address ?? portfolio.suggestedAddress,
          },
        }),
      };
    },
  };
}

export type MySiteBehavior = ReturnType<typeof useMySite>;
