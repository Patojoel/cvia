import { API_BASE_URL } from "@/app/config/env";
import type { components } from "@/shared/api/openapi";

import { asTemplate, type Portfolio } from "../../../models/Portfolio";
import type { ProjectDescription } from "../../../models/ProjectDescription";
import type { RequestProjectDescriptionCommand } from "../../../usecases/request-project-description/RequestProjectDescriptionCommand";
import type { SavePortfolioProjectCommand } from "../../../usecases/save-portfolio-project/SavePortfolioProjectCommand";
import { portfolioApiRoutes } from "../api-routes/portfolio-api-routes";

type Schemas = components["schemas"];
export type PortfolioApiDto = Schemas["PortfolioReadModel"];
export type ProjectDescriptionApiDto = Schemas["ProjectDescriptionReadModel"];
export type SavePortfolioApiRequest = Schemas["SavePortfolioRequest"];
export type SavePortfolioProjectApiRequest =
  Schemas["SavePortfolioProjectRequest"];
export type RequestProjectDescriptionApiRequest =
  Schemas["RequestProjectDescriptionRequest"];
export type RequestProjectDescriptionApiDto =
  Schemas["RequestProjectDescriptionResponse"];

/** `<img src>` direct : les cookies partent avec, l'image reste en cache du navigateur. */
const imageUrl = (imageId: string) =>
  `${API_BASE_URL.replace(/\/+$/, "")}/${portfolioApiRoutes.image(imageId)}`;

/** Toutes les conversions du module. */
export const PortfolioFactory = {
  fromApi: (dto: PortfolioApiDto): Portfolio => ({
    template: asTemplate(dto.template),
    intro: dto.intro,
    isSaved: dto.isSaved,
    projects: dto.projects.map((project) => ({
      id: project.id,
      title: project.title,
      role: project.role,
      description: project.description,
      links: [...project.links],
      images: project.imageIds.map((id) => ({ id, url: imageUrl(id) })),
    })),
  }),

  descriptionFromApi: (dto: ProjectDescriptionApiDto): ProjectDescription => ({
    id: dto.id,
    status:
      dto.status === "ready" || dto.status === "failed"
        ? dto.status
        : "writing",
    errorCode: dto.errorCode,
    text: dto.text,
  }),

  toProjectApi: (
    command: SavePortfolioProjectCommand,
  ): SavePortfolioProjectApiRequest => ({
    title: command.title,
    role: command.role,
    description: command.description,
    links: command.links,
  }),

  toDescriptionApi: (
    command: RequestProjectDescriptionCommand,
  ): RequestProjectDescriptionApiRequest => ({
    id: command.descriptionId,
    title: command.title.trim(),
    role: command.role.trim(),
    notes: command.notes.trim(),
    language: command.language,
  }),
};
