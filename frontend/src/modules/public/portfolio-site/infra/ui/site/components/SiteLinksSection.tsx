import type { SiteView } from "../../../../models/siteView";
import { useSiteText } from "../useSiteText";
import { SiteLinkList } from "./SiteLinks";

export function SiteLinksSection({ view }: { view: SiteView }) {
  const { text } = useSiteText();
  if (!view.sections.links) return null;
  return (
    <section className="ps-section ps-section--links" data-section="links">
      <h2 className="ps-small">{text("portfolioSite.links.title")}</h2>
      <SiteLinkList links={view.links} />
    </section>
  );
}
