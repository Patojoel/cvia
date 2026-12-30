import type { PortfolioSiteReadGateway } from "../../gateway/read/PortfolioSiteReadGateway";
import { sampleSite } from "./sampleSites";

export class FakePortfolioSiteReadGateway implements PortfolioSiteReadGateway {
  failure: Error | null = null;
  addresses: string[] = [];

  async getPortfolioSite(address: string) {
    this.addresses.push(address);
    if (this.failure) throw this.failure;
    return sampleSite();
  }
}
