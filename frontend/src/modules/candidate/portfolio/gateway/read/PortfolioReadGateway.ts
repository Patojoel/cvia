import type { Portfolio } from "../../models/Portfolio";
import type { ProjectDescription } from "../../models/ProjectDescription";

export interface PortfolioReadGateway {
  getMyPortfolio(signal?: AbortSignal): Promise<Portfolio>;
  getMyProjectDescription(
    descriptionId: string,
    signal?: AbortSignal,
  ): Promise<ProjectDescription>;
}
