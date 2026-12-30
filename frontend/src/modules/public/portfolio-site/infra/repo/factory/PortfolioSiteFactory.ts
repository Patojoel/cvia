import { API_BASE_URL } from "@/app/config/env";
import type { components } from "@/shared/api/openapi";

import type { PortfolioSite } from "../../../models/PortfolioSite";
import {
  isOwnSiteLink,
  linkSiteName,
  type SiteOrigin,
} from "../../../models/siteLinks";
import { readSiteStyle } from "../../../models/siteStyle";
import { portfolioSiteApiRoutes } from "../api-routes/portfolio-site-api-routes";

export type PublicPortfolioApiDto =
  components["schemas"]["PublicPortfolioReadModel"];

const absolute = (path: string) =>
  `${API_BASE_URL.replace(/\/+$/, "")}/${path}`;

/** Toutes les conversions du module. */
export const PortfolioSiteFactory = {
  fromApi: (dto: PublicPortfolioApiDto, origin: SiteOrigin): PortfolioSite => ({
    ...readSiteStyle(dto.template, dto.palette),
    language: dto.language === "en" ? "en" : "fr",
    photoUrl: dto.hasPhoto
      ? absolute(portfolioSiteApiRoutes.photo(origin.address))
      : null,
    isListed: dto.isListed,
    identity: { ...dto.identity },
    headline: dto.headline,
    intro: dto.intro,
    skills: [...dto.skills],
    experiences: dto.experiences.map((experience) => ({ ...experience })),
    educations: dto.educations.map((education) => ({ ...education })),
    links: dto.links
      .filter((link) => !isOwnSiteLink(link.url, origin))
      .map((link) => ({ url: link.url, site: linkSiteName(link.site) })),
    projects: dto.projects.map(({ images, links, ...project }) => ({
      ...project,
      links: links.filter((link) => !isOwnSiteLink(link, origin)),
      images: images.map(({ id, width, height }) => ({
        id,
        width,
        height,
        url: absolute(portfolioSiteApiRoutes.image(origin.address, id)),
      })),
    })),
  }),
};
