import type { CSSProperties, ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

import { longestWordWidth } from "../../../../models/displayName";
import { ContactWays, SiteFooter } from "../components/SiteContact";
import { SiteHeader } from "../components/SiteHeader";
import { SiteLinkList } from "../components/SiteLinks";
import { ProjectLink } from "../components/SiteLinkTo";
import { PathList } from "../components/SitePath";
import { Portrait, ProjectPicture } from "../components/SitePicture";
import { reveal } from "../components/reveal";
import { SiteSkills } from "../components/SiteSkills";
import { useSiteText } from "../useSiteText";
import type { TemplateProps } from "./TemplateProps";

function Tile({
  className,
  order = 0,
  section,
  children,
}: {
  className?: string;
  order?: number;
  section?: string;
  children: ReactNode;
}) {
  return (
    <div
      className={cn("pm-tile", className)}
      data-section={section}
      tabIndex={section ? -1 : undefined}
      {...reveal(order)}
    >
      {children}
    </div>
  );
}

/** Une horloge qui tourne, pour la ville : un dessin, pas une heure à lire. */
function Clock() {
  return (
    <svg viewBox="0 0 60 60" aria-hidden="true">
      <circle cx="30" cy="30" r="27" />
      <path className="pm-hour" d="M30 30V17" />
      <path className="pm-minute" d="M30 30V10" />
    </svg>
  );
}

/** Mosaïque : des blocs de tailles différentes, un par chose à savoir. */
export function MosaiqueSite({ view, navigation }: TemplateProps) {
  const { text, titleOf } = useSiteText();
  const { site, sections, projects, years } = view;
  const { fullName, headline: job, city } = site.identity;
  const number = years ?? projects.length;
  return (
    <>
      <SiteHeader view={view} />
      <div className="pm-grid">
        <Tile className={cn("pm-me", !site.photoUrl && "pm-me--solo")}>
          <div>
            <p>{text("portfolioSite.hello")}</p>
            <h1
              style={
                {
                  "--word-width": longestWordWidth(fullName).toFixed(2),
                } as CSSProperties
              }
            >
              {fullName}
            </h1>
            {site.headline.trim() && view.welcome !== job.trim() && (
              <p className="pm-welcome">{view.welcome}</p>
            )}
          </div>
          {site.photoUrl && <Portrait view={view} />}
        </Tile>
        {job.trim() && (
          <Tile className="pm-job" order={1}>
            <p>{text("portfolioSite.job")}</p>
            <h2>{job}</h2>
          </Tile>
        )}
        {number > 0 && (
          <Tile className={cn("pm-number", !city && "pm-wide")} order={2}>
            <b data-count={number}>{number}</b>
            <p>
              {text(years ? "portfolioSite.years" : "portfolioSite.works", {
                count: number,
              })}
            </p>
          </Tile>
        )}
        {city && (
          <Tile className={cn("pm-clock", number === 0 && "pm-wide")} order={3}>
            <Clock />
            <p>{city}</p>
          </Tile>
        )}
        {projects.map((project, index) => (
          <article
            key={project.id}
            className="pm-tile pm-project"
            data-section={index === 0 ? "work" : undefined}
            tabIndex={index === 0 ? -1 : undefined}
            {...reveal(index % 2)}
          >
            <ProjectPicture project={project} ratio={4 / 3} />
            <div>
              <h2>
                <ProjectLink
                  slug={project.slug}
                  navigation={navigation}
                  className="ps-cover"
                >
                  {titleOf(project)}
                </ProjectLink>
              </h2>
              {project.facts.length > 0 && (
                <p className="ps-facts">{project.facts.join(", ")}</p>
              )}
            </div>
          </article>
        ))}
        {sections.about && (
          <Tile
            className={cn("pm-half", !sections.skills && "pm-wide")}
            section="about"
          >
            <h2 className="ps-small">{text("portfolioSite.about.title")}</h2>
            <p className="pm-intro ps-pre">{site.intro}</p>
          </Tile>
        )}
        {sections.skills && (
          <Tile
            className={cn("pm-half", !sections.about && "pm-wide")}
            order={1}
          >
            <h2 className="ps-small">{text("portfolioSite.skills.title")}</h2>
            <SiteSkills skills={site.skills} />
          </Tile>
        )}
        {sections.path && (
          <Tile className="pm-wide" section="path">
            <h2 className="ps-small">{text("portfolioSite.path.title")}</h2>
            <PathList view={view} />
          </Tile>
        )}
        {sections.links && (
          <Tile className="pm-wide" section="links">
            <h2 className="ps-small">{text("portfolioSite.links.title")}</h2>
            <SiteLinkList links={view.links} />
          </Tile>
        )}
        <Tile className="pm-wide pm-contact" section="contact">
          <h2>{text("portfolioSite.contact.mosaique")}</h2>
          <ContactWays view={view} />
        </Tile>
      </div>
      <SiteFooter view={view} />
    </>
  );
}
