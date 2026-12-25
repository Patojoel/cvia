import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { PortfolioReadGateway } from "../../../gateway/read/PortfolioReadGateway";
import type { Portfolio } from "../../../models/Portfolio";
import type { ProjectDescription } from "../../../models/ProjectDescription";
import { portfolioApiRoutes } from "../api-routes/portfolio-api-routes";
import {
  PortfolioFactory,
  type PortfolioApiDto,
  type ProjectDescriptionApiDto,
} from "../factory/PortfolioFactory";

export class HttpPortfolioReadGateway
  extends HttpProvider
  implements PortfolioReadGateway
{
  async getMyPortfolio(signal?: AbortSignal): Promise<Portfolio> {
    const dto = await this.getWithResult<PortfolioApiDto>({
      url: portfolioApiRoutes.mine,
      signal,
    });
    return PortfolioFactory.fromApi(dto);
  }

  async getMyProjectDescription(
    descriptionId: string,
    signal?: AbortSignal,
  ): Promise<ProjectDescription> {
    const dto = await this.getWithResult<ProjectDescriptionApiDto>({
      url: portfolioApiRoutes.description(descriptionId),
      signal,
    });
    return PortfolioFactory.descriptionFromApi(dto);
  }
}
