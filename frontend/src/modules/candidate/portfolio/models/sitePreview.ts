import type { CvDocument } from "@/modules/candidate/cvs/models/CvDocument";
import { linkSiteOf } from "@/modules/candidate/cvs/models/cvLinks";
import type { CvLanguage } from "@/modules/candidate/documents/models/CvLayout";
import type { PortfolioSite } from "@/modules/public/portfolio-site/models/PortfolioSite";
import {
  isOwnSiteLink,
  linkSiteName,
  type SiteOrigin,
} from "@/modules/public/portfolio-site/models/siteLinks";

import { safeLink } from "./links";
import type { PortfolioProject, SiteLook, SiteSection } from "./Portfolio";

/**
 * Le site tel que l'API le donnera au visiteur, à partir du CV global et du
 * portfolio : une rubrique cachée arrive vide, le téléphone est caché tant qu'il
 * n'est pas allumé, la phrase vide devient le métier et la présentation vide le
 * résumé. Rien d'autre du CV n'est repris.
 */
export const previewSite = ({
  look,
  headline,
  intro,
  projects,
  cv,
  language,
  photoUrl,
  showsPhone,
  origin,
}: {
  look: SiteLook;
  headline: string;
  intro: string;
  projects: readonly PortfolioProject[];
  cv: CvDocument;
  language: CvLanguage;
  photoUrl: string | null;
  showsPhone: boolean;
  origin: SiteOrigin;
}): PortfolioSite => {
  const shows = (section: SiteSection) =>
    !look.hiddenSections.includes(section);
  const { fullName, headline: job, city, phone, email } = cv.identity;
  const isElsewhere = (url: string) => !isOwnSiteLink(url, origin);

  return {
    language,
    photoUrl,
    isListed: false,
    template: look.template,
    palette: look.palette,
    identity: {
      fullName,
      headline: job,
      city,
      email,
      phone: showsPhone ? phone : "",
    },
    headline: headline.trim() || job,
    intro: shows("about") ? intro.trim() || cv.summary : "",
    skills: shows("skills") ? [...cv.skills] : [],
    experiences: shows("path")
      ? cv.experiences.map(({ title, company, city, start, end }) => ({
          title,
          company,
          city,
          start,
          end,
        }))
      : [],
    educations: shows("path") ? cv.educations.map((e) => ({ ...e })) : [],
    links: shows("links")
      ? cv.links
          .filter((link) => safeLink(link.url) && isElsewhere(link.url))
          .map(({ url }) => ({
            url,
            site: linkSiteName(linkSiteOf(url) ?? "website"),
          }))
      : [],
    projects: projects.map((project) => ({
      ...project,
      links: project.links.filter(isElsewhere),
    })),
  };
};
