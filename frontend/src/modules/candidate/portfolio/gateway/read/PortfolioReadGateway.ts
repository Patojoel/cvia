import type { Portfolio } from "../../models/Portfolio";
import type { ProjectDescription } from "../../models/ProjectDescription";
import type { AddressCheck } from "../../models/siteAddress";

export interface PortfolioReadGateway {
  getMyPortfolio(signal?: AbortSignal): Promise<Portfolio>;
  checkAddress(address: string, signal?: AbortSignal): Promise<AddressCheck>;
  getMyProjectDescription(
    descriptionId: string,
    signal?: AbortSignal,
  ): Promise<ProjectDescription>;
}
