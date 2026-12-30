import type { PortfolioSite } from "../../models/PortfolioSite";

export interface PortfolioSiteReadGateway {
  getPortfolioSite(
    address: string,
    signal?: AbortSignal,
  ): Promise<PortfolioSite>;
}
