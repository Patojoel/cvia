import { useIntl } from "react-intl";

import type { PortfolioSiteMessage } from "@/lib/i18n/lang/portfolio-site/portfolio-site-fr";

import type { PortfolioSiteProject } from "../../../models/PortfolioSite";

/** Les textes du site, dans la langue du CV. */
export function useSiteText() {
  const intl = useIntl();
  const text = (
    id: PortfolioSiteMessage,
    values?: Record<string, string | number>,
  ): string => intl.formatMessage({ id }, values);

  return {
    text,
    titleOf: (project: PortfolioSiteProject) =>
      project.title.trim() || text("portfolioSite.project.untitled"),
  };
}
