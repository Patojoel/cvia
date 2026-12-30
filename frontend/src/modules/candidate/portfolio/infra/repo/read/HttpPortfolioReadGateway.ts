import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { PortfolioReadGateway } from "../../../gateway/read/PortfolioReadGateway";
import type { Portfolio } from "../../../models/Portfolio";
import type { ProjectDescription } from "../../../models/ProjectDescription";
import type { AddressCheck } from "../../../models/siteAddress";
import { portfolioApiRoutes } from "../api-routes/portfolio-api-routes";
import {
  PortfolioFactory,
  type MyPortfolioApiDto,
  type PortfolioAddressApiDto,
  type ProjectDescriptionApiDto,
} from "../factory/PortfolioFactory";

export class HttpPortfolioReadGateway
  extends HttpProvider
  implements PortfolioReadGateway
{
  async getMyPortfolio(signal?: AbortSignal): Promise<Portfolio> {
    const dto = await this.getWithResult<MyPortfolioApiDto>({
      url: portfolioApiRoutes.mine,
      signal,
    });
    return PortfolioFactory.fromApi(dto);
  }

  async checkAddress(
    address: string,
    signal?: AbortSignal,
  ): Promise<AddressCheck> {
    const dto = await this.getWithResult<PortfolioAddressApiDto>({
      url: portfolioApiRoutes.address(address),
      signal,
    });
    return PortfolioFactory.addressFromApi(dto);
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
