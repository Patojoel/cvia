import { reveal } from "../components/reveal";
import { SiteContact } from "../components/SiteContact";
import { SiteHeader } from "../components/SiteHeader";
import { ProjectLink } from "../components/SiteLinkTo";
import { SiteLinksSection } from "../components/SiteLinksSection";
import { SitePath } from "../components/SitePath";
import { Portrait, ProjectPicture } from "../components/SitePicture";
import { RisingWords } from "../components/SiteWords";
import { useSiteText } from "../useSiteText";
import type { TemplateProps } from "./TemplateProps";

/** Studio : sombre, les images s'ouvrent jusqu'à prendre toute la largeur. */
export function StudioSite({ view, navigation }: TemplateProps) {
  const { text, titleOf } = useSiteText();
  const { site, sections, projects } = view;
  return (
    <>
      <header className="pu-hero">
        <SiteHeader view={view} />
        <h1 data-reveal="">
          <RisingWords sentence={view.welcome || site.identity.fullName} />
        </h1>
        <div className="pu-by" {...reveal(1)}>
          <Portrait view={view} />
          <p>
            <strong>{site.identity.fullName}</strong>
            {view.jobAndCity.length > 0 && (
              <span>{view.jobAndCity.join(", ")}</span>
            )}
          </p>
        </div>
      </header>
      {sections.work && (
        <section className="pu-work" data-section="work" tabIndex={-1}>
          <h2 className="sr-only">{text("portfolioSite.nav.work")}</h2>
          {projects.map((project) => (
            <article key={project.id}>
              <div className="pu-open" data-progress="">
                <ProjectPicture project={project} ratio={5 / 3} />
              </div>
              <div className="pu-text">
                <h3 {...reveal()}>
                  <ProjectLink
                    slug={project.slug}
                    navigation={navigation}
                    className="ps-cover"
                  >
                    {titleOf(project)}
                  </ProjectLink>
                </h3>
                {(project.description || project.facts.length > 0) && (
                  <div {...reveal(1)}>
                    {project.description && (
                      <p className="ps-clip">{project.description}</p>
                    )}
                    {project.facts.length > 0 && (
                      <p className="ps-facts">{project.facts.join(", ")}</p>
                    )}
                  </div>
                )}
              </div>
            </article>
          ))}
        </section>
      )}
      {sections.about && (
        <section className="pu-about" data-section="about" tabIndex={-1}>
          <h2 className="sr-only">{text("portfolioSite.about.title")}</h2>
          <p className="ps-pre" {...reveal()}>
            {site.intro}
          </p>
        </section>
      )}
      {sections.skills && (
        <section className="pu-skills" data-section="skills">
          <h2 className="sr-only">{text("portfolioSite.skills.title")}</h2>
          <ul>
            {site.skills.map((skill, index) => (
              <li key={index} data-progress="">
                {skill}
              </li>
            ))}
          </ul>
        </section>
      )}
      <SitePath view={view} />
      <SiteLinksSection view={view} />
      <SiteContact view={view} title="portfolioSite.contact.studio" />
    </>
  );
}
