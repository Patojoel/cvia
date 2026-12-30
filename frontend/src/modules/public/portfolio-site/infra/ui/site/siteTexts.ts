import { withFrenchSpacing } from "@/lib/i18n/french-spacing";
import { portfolioSiteEnLang } from "@/lib/i18n/lang/portfolio-site/portfolio-site-en";
import { portfolioSiteFrLang } from "@/lib/i18n/lang/portfolio-site/portfolio-site-fr";
import type { CvLanguage } from "@/modules/candidate/documents/models/CvLayout";

/** Les deux langues partent avec le paquet du site : elles sont petites, et rien n'attend. */
export const SITE_TEXTS: Record<CvLanguage, Record<string, string>> = {
  fr: withFrenchSpacing(portfolioSiteFrLang),
  en: portfolioSiteEnLang,
};
