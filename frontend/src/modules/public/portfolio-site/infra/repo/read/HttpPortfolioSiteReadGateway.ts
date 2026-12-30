import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { PortfolioSiteReadGateway } from "../../../gateway/read/PortfolioSiteReadGateway";
import type { PortfolioSite } from "../../../models/PortfolioSite";
import { portfolioSiteApiRoutes } from "../api-routes/portfolio-site-api-routes";
import {
  PortfolioSiteFactory,
  type PublicPortfolioApiDto,
} from "../factory/PortfolioSiteFactory";

export class HttpPortfolioSiteReadGateway
  extends HttpProvider
  implements PortfolioSiteReadGateway
{
  async getPortfolioSite(
    address: string,
    signal?: AbortSignal,
  ): Promise<PortfolioSite> {
    const dto = await this.getWithResult<PublicPortfolioApiDto>({
      url: portfolioSiteApiRoutes.site(address),
      signal,
    });
    return PortfolioSiteFactory.fromApi(dto, {
      address,
      host: window.location.host,
    });
  }
}
