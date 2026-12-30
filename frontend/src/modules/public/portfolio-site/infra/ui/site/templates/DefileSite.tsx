import type { CSSProperties } from "react";

import { ChevronLeftIcon, ChevronRightIcon } from "lucide-react";

import type { SiteViewProject } from "../../../../models/siteView";
import type { SiteNavigation } from "../navigation";
import { reveal } from "../components/reveal";
import { SiteContact } from "../components/SiteContact";
import { SiteHeader } from "../components/SiteHeader";
import { ProjectLink, SectionLink } from "../components/SiteLinkTo";
import { SiteLinksSection } from "../components/SiteLinksSection";
import { SitePath } from "../components/SitePath";
import { Portrait, ProjectPicture } from "../components/SitePicture";
import { SiteSkills } from "../components/SiteSkills";
import { RisingWords } from "../components/SiteWords";
import { useSiteText } from "../useSiteText";
import type { TemplateProps } from "./TemplateProps";
import { useRail } from "./useRail";

/** La même hauteur pour toutes : la largeur suit le format de la photo. */
const railWidth = ({ images: [image] }: SiteViewProject) =>
  ({
    "--rail-wide": image ? (image.width / image.height).toFixed(3) : 1,
  }) as CSSProperties;

function Rail({
  projects,
  navigation,
}: {
  projects: SiteViewProject[];
  navigation: SiteNavigation;
}) {
  const { text, titleOf } = useSiteText();
  const [rail, bar, move] = useRail();
  return (
    <section className="pd-work" data-section="work" tabIndex={-1}>
      <div className="pd-head">
        <h2 {...reveal()}>{text("portfolioSite.nav.work")}</h2>
        {projects.length > 1 && (
          <span>
            <button
              type="button"
              aria-label={text("portfolioSite.rail.previous")}
              onClick={() => move(-1)}
            >
              <ChevronLeftIcon aria-hidden="true" />
            </button>
            <button
              type="button"
              aria-label={text("portfolioSite.rail.next")}
              onClick={() => move(1)}
            >
              <ChevronRightIcon aria-hidden="true" />
            </button>
          </span>
        )}
      </div>
      <ul ref={rail} className="pd-rail">
        {projects.map((project) => (
          <li key={project.id} style={railWidth(project)}>
            <ProjectPicture project={project} />
            <h3>
              <ProjectLink
                slug={project.slug}
                navigation={navigation}
                className="ps-cover"
              >
                {titleOf(project)}
              </ProjectLink>
            </h3>
            {project.facts.length > 0 && (
              <p className="ps-facts">{project.facts.join(", ")}</p>
            )}
          </li>
        ))}
      </ul>
      {projects.length > 1 && (
        <div className="pd-bar">
          <span ref={bar} />
        </div>
      )}
    </section>
  );
}

/** Défilé : les photos passent de côté, chacune dans son format. */
export function DefileSite({ view, navigation }: TemplateProps) {
  const { text } = useSiteText();
  const { site, sections, projects } = view;
  const who = [site.identity.fullName, ...view.jobAndCity].join(", ");
  return (
    <>
      <header>
        <SiteHeader view={view} />
        <div className="pd-hero">
          <div>
            <p {...reveal()}>{who}</p>
            <h1 data-reveal="">
              <RisingWords sentence={view.welcome || site.identity.fullName} />
            </h1>
            <SectionLink
              section={sections.work ? "work" : "contact"}
              className="ps-btn"
              {...reveal(2)}
            >
              {text(
                sections.work
                  ? "portfolioSite.cta.work"
                  : "portfolioSite.cta.contact",
              )}
            </SectionLink>
          </div>
          <div className="pd-arch" data-reveal="">
            <Portrait view={view} />
          </div>
        </div>
      </header>
      {sections.work && <Rail projects={projects} navigation={navigation} />}
      {(sections.about || sections.skills) && (
        <section
          className="pd-about"
          data-section={sections.about ? "about" : "skills"}
          tabIndex={-1}
        >
          <h2 className="sr-only">
            {text(
              sections.about
                ? "portfolioSite.about.title"
                : "portfolioSite.skills.title",
            )}
          </h2>
          {sections.about && (
            <p className="pd-intro ps-pre" {...reveal()}>
              {site.intro}
            </p>
          )}
          {sections.skills && <SiteSkills skills={site.skills} />}
        </section>
      )}
      <SitePath view={view} />
      <SiteLinksSection view={view} />
      <SiteContact view={view} title="portfolioSite.contact.defile" />
    </>
  );
}
