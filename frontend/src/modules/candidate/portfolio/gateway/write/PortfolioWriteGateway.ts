import type { AddPortfolioImageCommand } from "../../usecases/add-portfolio-image/AddPortfolioImageCommand";
import type { DeletePortfolioImageCommand } from "../../usecases/delete-portfolio-image/DeletePortfolioImageCommand";
import type { DeletePortfolioProjectCommand } from "../../usecases/delete-portfolio-project/DeletePortfolioProjectCommand";
import type { PublishSiteCommand } from "../../usecases/publish-site/PublishSiteCommand";
import type { RequestProjectDescriptionCommand } from "../../usecases/request-project-description/RequestProjectDescriptionCommand";
import type { RequestProjectDescriptionResponse } from "../../usecases/request-project-description/RequestProjectDescriptionResponse";
import type { SavePortfolioCommand } from "../../usecases/save-portfolio/SavePortfolioCommand";
import type { SavePortfolioProjectCommand } from "../../usecases/save-portfolio-project/SavePortfolioProjectCommand";

export interface PortfolioWriteGateway {
  savePortfolio(command: SavePortfolioCommand): Promise<void>;
  publishSite(command: PublishSiteCommand): Promise<void>;
  unpublishSite(): Promise<void>;
  saveProject(command: SavePortfolioProjectCommand): Promise<void>;
  deleteProject(command: DeletePortfolioProjectCommand): Promise<void>;
  addImage(command: AddPortfolioImageCommand): Promise<void>;
  deleteImage(command: DeletePortfolioImageCommand): Promise<void>;
  requestDescription(
    command: RequestProjectDescriptionCommand,
  ): Promise<RequestProjectDescriptionResponse>;
}
