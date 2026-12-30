import type { PublicPagesReadGateway } from "../pages/gateway/read/PublicPagesReadGateway";
import type { PortfolioSiteReadGateway } from "../portfolio-site/gateway/read/PortfolioSiteReadGateway";

export interface PublicDependencies {
  pages: {
    publicPagesReadGateway: PublicPagesReadGateway;
  };
  portfolioSite: {
    portfolioSiteReadGateway: PortfolioSiteReadGateway;
  };
}
