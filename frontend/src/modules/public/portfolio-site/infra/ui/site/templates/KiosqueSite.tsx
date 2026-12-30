import type { CSSProperties } from "react";

import { ProjectPicture } from "../components/SitePicture";
import { reveal } from "../components/reveal";
import { SiteContact } from "../components/SiteContact";
import { SiteHeader } from "../components/SiteHeader";
import { ProjectLink, SectionLink } from "../components/SiteLinkTo";
import { SiteLinksSection } from "../components/SiteLinksSection";
import { SitePath } from "../components/SitePath";
import { BigName, LitWords } from "../components/SiteWords";
import { useSiteText } from "../useSiteText";
import type { TemplateProps } from "./TemplateProps";

/** Assez de mots pour qu'une moitié du bandeau dépasse toujours l'écran. */
const BAND_WORDS = 14;

function SkillsBand({ skills }: { skills: string[] }) {
  const repeats = Math.ceil(BAND_WORDS / skills.length);
  const half = Array.from({ length: repeats }).flatMap(() => skills);
  return (
    <>
      <ul className="sr-only">
        {skills.map((skill, index) => (
          <li key={index}>{skill}</li>
        ))}
      </ul>
      <div className="pk-band" aria-hidden="true">
        <div>
          {[...half, ...half].map((skill, index) => (
            <span key={index}>{skill}</span>
          ))}
        </div>
      </div>
    </>
  );
}

/** Kiosque : le nom en très grand, les réalisations en cartes qui s'empilent. */
export function KiosqueSite({ view, navigation }: TemplateProps) {
  const { text, titleOf } = useSiteText();
  const { site, sections, projects } = view;
  return (
    <>
      <header className="pk-hero">
        <SiteHeader view={view} />
        <BigName name={site.identity.fullName} className="pk-name" />
        <div className="pk-sub">
          {view.welcome && <p {...reveal()}>{view.welcome}</p>}
          <SectionLink section="contact" className="ps-btn" {...reveal(1)}>
            {text("portfolioSite.cta.contact")}
          </SectionLink>
        </div>
      </header>
      {sections.skills && <SkillsBand skills={site.skills} />}
      {sections.work && (
        <section className="pk-work" data-section="work" tabIndex={-1}>
          <h2 className="sr-only">{text("portfolioSite.nav.work")}</h2>
          {projects.map((project, index) => (
            <article
              key={project.id}
              className={`pk-card pk-card--${index % 4}`}
              style={{ "--k": Math.min(index, 5) } as CSSProperties}
            >
              <div>
                <h3>{titleOf(project)}</h3>
                {project.facts.length > 0 && (
                  <p className="ps-facts">{project.facts.join(", ")}</p>
                )}
                {project.description && (
                  <p className="ps-clip">{project.description}</p>
                )}
                <ProjectLink
                  slug={project.slug}
                  navigation={navigation}
                  className="ps-btn ps-cover"
                  aria-label={text("portfolioSite.project.openNamed", {
                    title: titleOf(project),
                  })}
                >
                  {text("portfolioSite.project.open")}
                </ProjectLink>
              </div>
              <ProjectPicture project={project} ratio={4 / 3} />
            </article>
          ))}
        </section>
      )}
      {sections.about && (
        <section className="pk-about" data-section="about" tabIndex={-1}>
          <h2 className="sr-only">{text("portfolioSite.about.title")}</h2>
          <LitWords text={site.intro} className="pk-say" />
        </section>
      )}
      <SitePath view={view} />
      <SiteLinksSection view={view} />
      <SiteContact view={view} title="portfolioSite.contact.kiosque" />
    </>
  );
}
