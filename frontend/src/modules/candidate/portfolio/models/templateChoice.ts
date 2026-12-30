import {
  recommendedTemplate,
  TEMPLATE_STYLES,
  type SitePalette,
  type SiteTemplate,
} from "@/modules/public/portfolio-site/models/siteStyle";

export interface StyleChoice {
  template: SiteTemplate;
  palette: SitePalette;
}

/**
 * UC-116 R3 : ce qui vient d'être touché, sinon ce qui est enregistré, sinon le
 * modèle conseillé d'après le métier, avec sa couleur.
 */
export const styleChoice = (
  picked: StyleChoice | null,
  portfolio: (StyleChoice & { isSaved: boolean }) | undefined,
  jobTitle: string,
): StyleChoice => {
  if (picked) return picked;
  if (portfolio?.isSaved)
    return { template: portfolio.template, palette: portfolio.palette };
  const template = recommendedTemplate(jobTitle);
  return { template, palette: TEMPLATE_STYLES[template].palette };
};
