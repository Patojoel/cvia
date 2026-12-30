import type { SiteView } from "../../../../models/siteView";
import { useSiteText } from "../useSiteText";
import { SectionLink } from "./SiteLinkTo";

/** Le nom et les rubriques présentes ; sur un téléphone, il reste le contact. */
export function SiteHeader({ view }: { view: SiteView }) {
  const { text } = useSiteText();
  const { sections, site } = view;
  return (
    <div className="ps-top">
      <SectionLink section="top" className="ps-me">
        {site.identity.fullName}
      </SectionLink>
      <nav aria-label={text("portfolioSite.nav.label")}>
        {sections.work && (
          <SectionLink section="work">
            {text("portfolioSite.nav.work")}
          </SectionLink>
        )}
        {sections.about && (
          <SectionLink section="about">
            {text("portfolioSite.nav.about")}
          </SectionLink>
        )}
        {sections.path && (
          <SectionLink section="path">
            {text("portfolioSite.nav.path")}
          </SectionLink>
        )}
        <SectionLink section="contact">
          {text("portfolioSite.nav.contact")}
        </SectionLink>
      </nav>
    </div>
  );
}
