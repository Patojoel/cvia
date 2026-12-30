import type { PortfolioSiteExperience } from "./PortfolioSite";

/** « 2019-03 » ou « 2019 » en nombre de mois ; `null` : pas une date du CV. */
const toMonths = (date: string): number | null => {
  const parts = /^\s*(\d{4})(?:-(\d{2}))?/.exec(date);
  if (!parts) return null;
  return Number(parts[1]) * 12 + (parts[2] ? Number(parts[2]) - 1 : 0);
};

/**
 * Les années de travail du CV, sans compter deux fois deux postes tenus en même
 * temps ni les périodes sans poste. `null` : moins d'un an, ou aucune date.
 */
export const yearsOfWork = (
  experiences: readonly PortfolioSiteExperience[],
  today: Date,
): number | null => {
  const now = today.getFullYear() * 12 + today.getMonth();
  const periods = experiences
    .flatMap(({ start, end }) => {
      const from = toMonths(start);
      const to = end.trim() ? toMonths(end) : now;
      return from === null || to === null || to <= from
        ? []
        : [{ from, to: Math.min(to, now) }];
    })
    .sort((a, b) => a.from - b.from);

  let months = 0;
  let reached = 0;
  for (const { from, to } of periods) {
    months += Math.max(0, to - Math.max(from, reached));
    reached = Math.max(reached, to);
  }
  const years = Math.floor(months / 12);
  return years > 0 ? years : null;
};
