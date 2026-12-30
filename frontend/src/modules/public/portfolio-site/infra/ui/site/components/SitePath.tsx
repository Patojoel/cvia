import { sitePeriod } from "../../../../models/PortfolioSite";
import type { SiteView } from "../../../../models/siteView";
import { useSiteText } from "../useSiteText";
import { reveal } from "./reveal";

const join = (...parts: string[]) =>
  parts.filter((part) => part.trim()).join(", ");

/** Le parcours du CV, sans les missions : les postes puis les diplômes. */
export function PathList({ view }: { view: SiteView }) {
  const { text } = useSiteText();
  const words = {
    since: (start: string) => text("portfolioSite.path.since", { start }),
    range: (start: string, end: string) =>
      text("portfolioSite.path.range", { start, end }),
  };
  const rows = [
    ...view.site.experiences.map((experience) => ({
      period: sitePeriod(experience.start, experience.end, words),
      title: join(experience.title, experience.company),
      city: experience.city,
    })),
    ...view.site.educations.map((education) => ({
      period: education.year,
      title: join(education.degree, education.school),
      city: education.city,
    })),
  ];
  return (
    <ul className="ps-path">
      {rows.map((row, index) => (
        <li key={index} {...reveal(Math.min(index, 5))}>
          <strong>{row.title}</strong>
          <span>{row.city}</span>
          <span>{row.period}</span>
        </li>
      ))}
    </ul>
  );
}

export function SitePath({ view }: { view: SiteView }) {
  const { text } = useSiteText();
  if (!view.sections.path) return null;
  return (
    <section className="ps-section" data-section="path" tabIndex={-1}>
      <h2 className="ps-small">{text("portfolioSite.path.title")}</h2>
      <PathList view={view} />
    </section>
  );
}
