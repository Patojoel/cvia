import { reveal } from "../components/reveal";
import { SiteContact } from "../components/SiteContact";
import { ProjectLink, SectionLink } from "../components/SiteLinkTo";
import { SiteLinksSection } from "../components/SiteLinksSection";
import { PathList } from "../components/SitePath";
import { Portrait, ProjectPicture } from "../components/SitePicture";
import { SiteSkills } from "../components/SiteSkills";
import { useSiteText } from "../useSiteText";
import type { TemplateProps } from "./TemplateProps";

/** Fil : l'identité reste à gauche, le parcours se dessine en descendant. */
export function FilSite({ view, navigation }: TemplateProps) {
  const { text, titleOf } = useSiteText();
  const { site, sections, projects } = view;
  const { fullName, headline: job, city } = site.identity;
  const hasOwnSentence = view.welcome !== job.trim();
  const menu = [
    sections.about && (["about", "portfolioSite.nav.about"] as const),
    sections.path && (["path", "portfolioSite.nav.path"] as const),
    sections.work && (["work", "portfolioSite.nav.work"] as const),
    ["contact", "portfolioSite.nav.contact"] as const,
  ].filter((entry) => entry !== false);
  return (
    <div className="pf-two">
      <header className="pf-side">
        <div>
          <Portrait view={view} />
          <h1>{fullName}</h1>
          <p className="pf-job">{[job, city].filter(Boolean).join(", ")}</p>
          {hasOwnSentence && view.welcome && <p>{view.welcome}</p>}
        </div>
        <nav aria-label={text("portfolioSite.nav.label")}>
          {menu.map(([section, label]) => (
            <SectionLink key={section} section={section} data-spy={section}>
              <i aria-hidden="true" />
              {text(label)}
            </SectionLink>
          ))}
        </nav>
      </header>
      <div className="pf-main">
        {(sections.about || sections.skills) && (
          <section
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
              <p className="pf-intro ps-pre" {...reveal()}>
                {site.intro}
              </p>
            )}
            {sections.skills && <SiteSkills skills={site.skills} />}
          </section>
        )}
        {sections.path && (
          <section data-section="path" tabIndex={-1}>
            <h2 className="pf-title">{text("portfolioSite.path.title")}</h2>
            <div className="pf-line" data-progress="">
              <PathList view={view} />
            </div>
          </section>
        )}
        {sections.work && (
          <section data-section="work" tabIndex={-1}>
            <h2 className="pf-title">{text("portfolioSite.nav.work")}</h2>
            {projects.map((project) => (
              <article key={project.id} className="pf-project" {...reveal()}>
                <ProjectPicture project={project} ratio={3 / 2} />
                <div>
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
                  {project.description && (
                    <p className="ps-clip">{project.description}</p>
                  )}
                </div>
              </article>
            ))}
          </section>
        )}
        <SiteLinksSection view={view} />
        <SiteContact view={view} title="portfolioSite.contact.fil" />
      </div>
    </div>
  );
}
