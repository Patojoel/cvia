import { useState } from "react";

import type { SiteViewProject } from "../../../../models/siteView";
import type { SiteNavigation } from "../navigation";
import { reveal } from "../components/reveal";
import { SiteContact } from "../components/SiteContact";
import { SiteHeader } from "../components/SiteHeader";
import { ProjectLink } from "../components/SiteLinkTo";
import { SiteLinksSection } from "../components/SiteLinksSection";
import { SitePath } from "../components/SitePath";
import { ProjectPicture } from "../components/SitePicture";
import { RisingWords } from "../components/SiteWords";
import { useSiteText } from "../useSiteText";
import type { TemplateProps } from "./TemplateProps";

function Contents({
  projects,
  navigation,
}: {
  projects: SiteViewProject[];
  navigation: SiteNavigation;
}) {
  const { text, titleOf } = useSiteText();
  const [open, setOpen] = useState(0);
  return (
    <section className="pl-work" data-section="work" tabIndex={-1}>
      <h2 className="sr-only">{text("portfolioSite.nav.work")}</h2>
      <ul>
        {projects.map((project, index) => (
          <li
            key={project.id}
            className="pl-row"
            data-open={index === open || undefined}
            // Une souris montre la photo en passant ; un doigt touche la ligne.
            onPointerEnter={(event) => {
              if (event.pointerType === "mouse") setOpen(index);
            }}
            {...reveal(Math.min(index, 5))}
          >
            <h3>
              <button
                type="button"
                aria-expanded={index === open}
                onClick={() => setOpen(index)}
              >
                <span>{titleOf(project)}</span>
                {project.year.trim() && <small>{project.year}</small>}
              </button>
            </h3>
            <div className="pl-fold">
              <div>
                <ProjectPicture project={project} ratio={3 / 2} />
                {[project.role, project.place].some((fact) => fact.trim()) && (
                  <p className="ps-facts">
                    {[project.role, project.place]
                      .filter((fact) => fact.trim())
                      .join(", ")}
                  </p>
                )}
                {project.description && (
                  <p className="ps-clip">{project.description}</p>
                )}
                <ProjectLink
                  slug={project.slug}
                  navigation={navigation}
                  className="ps-link"
                  aria-label={text("portfolioSite.project.openNamed", {
                    title: titleOf(project),
                  })}
                >
                  {text("portfolioSite.project.open")}
                </ProjectLink>
              </div>
            </div>
          </li>
        ))}
      </ul>
      {/* La même photo que dans la ligne, en grand : pour les yeux seulement. */}
      <div className="pl-show" aria-hidden="true">
        {projects.map((project, index) => (
          <div key={project.id} data-open={index === open || undefined}>
            <ProjectPicture project={project} ratio={4 / 3} />
          </div>
        ))}
      </div>
    </section>
  );
}

/** Sommaire : une liste élégante, dont la photo apparaît ligne par ligne. */
export function SommaireSite({ view, navigation }: TemplateProps) {
  const { text } = useSiteText();
  const { site, sections, projects } = view;
  return (
    <>
      <header className="pl-hero">
        <SiteHeader view={view} />
        <h1 data-reveal="">
          <RisingWords sentence={view.welcome || site.identity.fullName} />
        </h1>
        {view.jobAndCity.length > 0 && (
          <p {...reveal()}>{view.jobAndCity.join(", ")}</p>
        )}
      </header>
      {sections.work && (
        <Contents projects={projects} navigation={navigation} />
      )}
      {(sections.about || sections.skills) && (
        <section
          className="pl-about"
          data-section={sections.about ? "about" : "skills"}
          tabIndex={-1}
        >
          <h2 className="ps-small">
            {text(
              sections.about
                ? "portfolioSite.about.title"
                : "portfolioSite.skills.title",
            )}
          </h2>
          <div>
            {sections.about && (
              <p className="pl-intro ps-pre" {...reveal()}>
                {site.intro}
              </p>
            )}
            {sections.skills && (
              <p {...reveal(1)}>{`${site.skills.join(", ")}.`}</p>
            )}
          </div>
        </section>
      )}
      <SitePath view={view} />
      <SiteLinksSection view={view} />
      <SiteContact view={view} title="portfolioSite.contact.sommaire" />
    </>
  );
}
