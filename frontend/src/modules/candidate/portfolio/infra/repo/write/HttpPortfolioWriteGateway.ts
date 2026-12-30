import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { PortfolioWriteGateway } from "../../../gateway/write/PortfolioWriteGateway";
import type { AddPortfolioImageCommand } from "../../../usecases/add-portfolio-image/AddPortfolioImageCommand";
import type { DeletePortfolioImageCommand } from "../../../usecases/delete-portfolio-image/DeletePortfolioImageCommand";
import type { DeletePortfolioProjectCommand } from "../../../usecases/delete-portfolio-project/DeletePortfolioProjectCommand";
import type { PublishSiteCommand } from "../../../usecases/publish-site/PublishSiteCommand";
import type { RequestProjectDescriptionCommand } from "../../../usecases/request-project-description/RequestProjectDescriptionCommand";
import type { RequestProjectDescriptionResponse } from "../../../usecases/request-project-description/RequestProjectDescriptionResponse";
import type { SavePortfolioCommand } from "../../../usecases/save-portfolio/SavePortfolioCommand";
import type { SavePortfolioProjectCommand } from "../../../usecases/save-portfolio-project/SavePortfolioProjectCommand";
import { portfolioApiRoutes } from "../api-routes/portfolio-api-routes";
import {
  PortfolioFactory,
  type PublishSiteApiRequest,
  type RequestProjectDescriptionApiDto,
  type RequestProjectDescriptionApiRequest,
  type SaveMyPortfolioApiRequest,
  type SaveMyPortfolioProjectApiRequest,
} from "../factory/PortfolioFactory";

export class HttpPortfolioWriteGateway
  extends HttpProvider
  implements PortfolioWriteGateway
{
  async savePortfolio(command: SavePortfolioCommand): Promise<void> {
    await this.putWithResult<unknown, SaveMyPortfolioApiRequest>({
      url: portfolioApiRoutes.mine,
      command: PortfolioFactory.toSaveApi(command),
    });
  }

  async publishSite(command: PublishSiteCommand): Promise<void> {
    await this.putWithResult<unknown, PublishSiteApiRequest>({
      url: portfolioApiRoutes.site,
      command: PortfolioFactory.toPublishApi(command),
    });
  }

  unpublishSite(): Promise<void> {
    return this.deleteWithResult({ url: portfolioApiRoutes.site });
  }

  async saveProject(command: SavePortfolioProjectCommand): Promise<void> {
    await this.putWithResult<unknown, SaveMyPortfolioProjectApiRequest>({
      url: portfolioApiRoutes.project(command.projectId),
      command: PortfolioFactory.toProjectApi(command),
    });
  }

  deleteProject(command: DeletePortfolioProjectCommand): Promise<void> {
    return this.deleteWithResult({
      url: portfolioApiRoutes.project(command.projectId),
    });
  }

  async addImage(command: AddPortfolioImageCommand): Promise<void> {
    const data = new FormData();
    data.append(
      "image",
      command.image,
      command.image.type === "image/jpeg" ? "image.jpg" : "image.webp",
    );
    await this.putFileWithResult<unknown>({
      url: portfolioApiRoutes.projectImage(command.projectId, command.imageId),
      data,
    });
  }

  deleteImage(command: DeletePortfolioImageCommand): Promise<void> {
    return this.deleteWithResult({
      url: portfolioApiRoutes.projectImage(command.projectId, command.imageId),
    });
  }

  async requestDescription(
    command: RequestProjectDescriptionCommand,
  ): Promise<RequestProjectDescriptionResponse> {
    const body = await this.postWithResult<
      RequestProjectDescriptionApiDto,
      RequestProjectDescriptionApiRequest
    >({
      url: portfolioApiRoutes.descriptions,
      command: PortfolioFactory.toDescriptionApi(command),
      idempotencyKey: command.idempotencyKey,
    });
    return body;
  }
}
