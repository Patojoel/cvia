import { API_BASE_URL } from "@/app/config/env";
import type { components } from "@/shared/api/openapi";
import { readSiteStyle } from "@/modules/public/portfolio-site/models/siteStyle";

import { SITE_SECTIONS, type Portfolio } from "../../../models/Portfolio";
import type { ProjectDescription } from "../../../models/ProjectDescription";
import type { AddressCheck } from "../../../models/siteAddress";
import type { PublishSiteCommand } from "../../../usecases/publish-site/PublishSiteCommand";
import type { RequestProjectDescriptionCommand } from "../../../usecases/request-project-description/RequestProjectDescriptionCommand";
import type { SavePortfolioCommand } from "../../../usecases/save-portfolio/SavePortfolioCommand";
import type { SavePortfolioProjectCommand } from "../../../usecases/save-portfolio-project/SavePortfolioProjectCommand";
import { portfolioApiRoutes } from "../api-routes/portfolio-api-routes";

type Schemas = components["schemas"];
export type MyPortfolioApiDto = Schemas["PortfolioReadModel"];
export type SaveMyPortfolioApiRequest = Schemas["SavePortfolioRequest"];
export type SaveMyPortfolioProjectApiRequest =
  Schemas["SavePortfolioProjectRequest"];
export type PublishSiteApiRequest = Schemas["PublishSiteRequest"];
export type PortfolioAddressApiDto = Schemas["SiteAddressReadModel"];
export type ProjectDescriptionApiDto = Schemas["ProjectDescriptionReadModel"];
export type RequestProjectDescriptionApiRequest =
  Schemas["RequestProjectDescriptionRequest"];
export type RequestProjectDescriptionApiDto =
  Schemas["RequestProjectDescriptionResponse"];

/** `<img src>` direct : les cookies partent avec, l'image reste en cache du navigateur. */
const imageUrl = (imageId: string) =>
  `${API_BASE_URL.replace(/\/+$/, "")}/${portfolioApiRoutes.image(imageId)}`;

/** Toutes les conversions du module. */
export const PortfolioFactory = {
  fromApi: (dto: MyPortfolioApiDto): Portfolio => ({
    ...readSiteStyle(dto.template, dto.palette),
    hiddenSections: SITE_SECTIONS.filter((section) =>
      dto.hiddenSections.includes(section),
    ),
    headline: dto.headline,
    intro: dto.intro,
    site: dto.site && { ...dto.site },
    suggestedAddress: dto.suggestedAddress,
    isSaved: dto.isSaved,
    projects: dto.projects.map(({ images, links, ...project }) => ({
      ...project,
      links: [...links],
      images: images.map(({ id, width, height }) => ({
        id,
        width,
        height,
        url: imageUrl(id),
      })),
    })),
  }),

  /** Tout ce que l'API remplace, avec ce qui change. */
  toSaveCommand: (
    portfolio: Portfolio,
    intent: SavePortfolioCommand["intent"],
    changes: Partial<Omit<SavePortfolioCommand, "intent">> = {},
  ): SavePortfolioCommand => {
    const next = { ...portfolio, ...changes };
    return {
      intent,
      template: next.template,
      palette: next.palette,
      hiddenSections: [...next.hiddenSections],
      headline: next.headline.trim(),
      intro: next.intro.trim(),
    };
  },

  /** L'intention ne sert qu'à l'annonce : elle ne part pas. */
  toSaveApi: (command: SavePortfolioCommand): SaveMyPortfolioApiRequest => ({
    template: command.template,
    palette: command.palette,
    hiddenSections: command.hiddenSections,
    headline: command.headline,
    intro: command.intro,
  }),

  toPublishApi: (command: PublishSiteCommand): PublishSiteApiRequest => ({
    address: command.address,
    showsPhone: command.showsPhone,
    isListed: command.isListed,
  }),

  addressFromApi: (dto: PortfolioAddressApiDto): AddressCheck => ({
    address: dto.address,
    isFree: dto.isFree,
    suggestion: dto.suggestion,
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
  ): SaveMyPortfolioProjectApiRequest => ({
    title: command.title,
    role: command.role,
    year: command.year,
    place: command.place,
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
