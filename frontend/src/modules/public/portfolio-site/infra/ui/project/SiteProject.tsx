import { ChevronLeftIcon } from "lucide-react";

import { nextProject, type PortfolioSite } from "../../../models/PortfolioSite";
import type { SiteView, SiteViewProject } from "../../../models/siteView";
import { reveal } from "../site/components/reveal";
import { SiteContact } from "../site/components/SiteContact";
import { SiteLinkList } from "../site/components/SiteLinks";
import {
  HomeLink,
  ProjectLink,
  SectionLink,
} from "../site/components/SiteLinkTo";
import { SitePicture } from "../site/components/SitePicture";
import type { SiteNavigation } from "../site/navigation";
import { SiteFrame } from "../site/SiteFrame";
import { usePortfolioSite } from "../site/usePortfolioSite";
import { useSiteText } from "../site/useSiteText";

/** UC-109 R7 : la page d'un projet. Rien quand l'adresse ne correspond à aucun. */
export function SiteProject({
  site,
  slug,
  navigation,
}: {
  site: PortfolioSite;
  slug: string;
  navigation: SiteNavigation;
}) {
  const { view } = usePortfolioSite(site);
  const project = view.projects.find((candidate) => candidate.slug === slug);
  if (!project) return null;
  return (
    <SiteFrame site={site} className="psite--project">
      <ProjectPage view={view} project={project} navigation={navigation} />
    </SiteFrame>
  );
}

function ProjectPage({
  view,
  project,
  navigation,
}: {
  view: SiteView;
  project: SiteViewProject;
  navigation: SiteNavigation;
}) {
  const { text, titleOf } = useSiteText();
  const title = titleOf(project);
  const following = nextProject(view.projects, project.id);
  const next = view.projects.find(
    (candidate) => candidate.id === following?.id,
  );

  return (
    <>
      <div className="ps-top">
        <HomeLink navigation={navigation} className="ps-back">
          <ChevronLeftIcon aria-hidden="true" />
          {text("portfolioSite.project.back")}
        </HomeLink>
        <nav aria-label={text("portfolioSite.nav.label")}>
          <SectionLink section="contact">
            {text("portfolioSite.nav.contact")}
          </SectionLink>
        </nav>
      </div>
      <article className="pp-page">
        <header>
          <h1 {...reveal()}>{title}</h1>
          {project.facts.length > 0 && (
            <p className="ps-facts" {...reveal(1)}>
              {project.facts.join(", ")}
            </p>
          )}
          {project.description && (
            <p className="pp-text ps-pre" {...reveal(2)}>
              {project.description}
            </p>
          )}
          {project.externalLinks.length > 0 && (
            <SiteLinkList
              links={project.externalLinks.map((link) => ({
                href: link.href,
                label: text("portfolioSite.project.visit", {
                  site: link.label,
                }),
              }))}
            />
          )}
        </header>
        {project.images.length > 0 && (
          <div className="pp-gallery">
            {project.images.map((image, index) => (
              <SitePicture
                key={image.id}
                image={image}
                alt={text("portfolioSite.image", {
                  number: index + 1,
                  title,
                })}
                eager={index === 0}
              />
            ))}
          </div>
        )}
      </article>
      {next && (
        <ProjectLink
          slug={next.slug}
          navigation={navigation}
          className="pp-next"
        >
          <span>{text("portfolioSite.project.next")}</span>
          <strong>{titleOf(next)}</strong>
        </ProjectLink>
      )}
      <SiteContact view={view} title="portfolioSite.contact.project" />
    </>
  );
}
