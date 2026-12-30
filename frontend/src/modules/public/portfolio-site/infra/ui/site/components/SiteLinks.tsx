import type { SiteExternalLink } from "../../../../models/siteView";

/** Des liens vers d'autres sites : le visiteur voit le nom avant de toucher. */
export function SiteLinkList({ links }: { links: SiteExternalLink[] }) {
  return (
    <ul className="ps-links">
      {links.map((link, index) => (
        <li key={index}>
          <a
            href={link.href}
            target="_blank"
            rel="noopener noreferrer nofollow"
          >
            {link.label}
          </a>
        </li>
      ))}
    </ul>
  );
}
