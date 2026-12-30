import { lazyGateway } from "@/shared/utils/lazyGateway";

import type { PublicPagesReadGateway } from "../pages/gateway/read/PublicPagesReadGateway";
import type { PortfolioSiteReadGateway } from "../portfolio-site/gateway/read/PortfolioSiteReadGateway";
import type { PublicDependencies } from "./PublicDependencies";

export const publicExtraArgument: PublicDependencies = {
  pages: {
    publicPagesReadGateway: lazyGateway<PublicPagesReadGateway>(
      async () =>
        new (
          await import("../pages/infra/repo/read/HttpPublicPagesReadGateway")
        ).HttpPublicPagesReadGateway(),
    ),
  },
  portfolioSite: {
    portfolioSiteReadGateway: lazyGateway<PortfolioSiteReadGateway>(
      async () =>
        new (
          await import("../portfolio-site/infra/repo/read/HttpPortfolioSiteReadGateway")
        ).HttpPortfolioSiteReadGateway(),
    ),
  },
};
