import type { PortfolioSiteMessage } from "@/lib/i18n/lang/portfolio-site/portfolio-site-fr";

import type { SiteView } from "../../../../models/siteView";
import { useSiteText } from "../useSiteText";
import { reveal } from "./reveal";
import { SiteLinkList } from "./SiteLinks";

/** WhatsApp ou l'appel, puis l'e-mail ; sans l'un ni l'autre, les liens du CV. */
export function ContactWays({ view }: { view: SiteView }) {
  const { text } = useSiteText();
  const { email } = view.site.identity;
  const hasPhone = !!view.whatsapp || !!view.phone;
  if (!hasPhone && !email)
    return view.links.length > 0 ? <SiteLinkList links={view.links} /> : null;
  return (
    <div className="ps-ways" {...reveal(1)}>
      {view.whatsapp ? (
        <a
          href={view.whatsapp}
          className="ps-btn"
          target="_blank"
          rel="noopener noreferrer"
        >
          {text("portfolioSite.cta.whatsapp")}
        </a>
      ) : (
        view.phone && (
          <a href={view.phone} className="ps-btn">
            {text("portfolioSite.cta.call")}
          </a>
        )
      )}
      {email && !hasPhone && (
        <a href={`mailto:${email}`} className="ps-btn">
          {text("portfolioSite.cta.mail")}
        </a>
      )}
      {email && (
        <a href={`mailto:${email}`} className="ps-link">
          {email}
        </a>
      )}
    </div>
  );
}

export function SiteFooter({ view }: { view: SiteView }) {
  const { text } = useSiteText();
  const { fullName, city } = view.site.identity;
  return (
    <footer className="ps-foot">
      <span>{[fullName, city].filter(Boolean).join(", ")}</span>
      <span>{text("portfolioSite.footer.made")}</span>
    </footer>
  );
}

/** Le contact et le pied de page, à la fin d'un site. */
export function SiteContact({
  view,
  title,
}: {
  view: SiteView;
  title: PortfolioSiteMessage;
}) {
  const { text } = useSiteText();
  return (
    <section className="ps-contact" data-section="contact" tabIndex={-1}>
      <h2 {...reveal()}>{text(title)}</h2>
      <ContactWays view={view} />
      <SiteFooter view={view} />
    </section>
  );
}
