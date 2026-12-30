import type { PortfolioImage, PortfolioProject } from "./Portfolio";

/** Les photos d'exemple, par réalisation : deux, deux, puis une. */
const GROUPS = [[0, 1], [2, 3], [4]];

/**
 * UC-116 R3 : tant qu'il n'y a aucune réalisation, des exemples remplissent
 * l'aperçu. Ils ne vivent que dans cet aperçu : jamais enregistrés ni en ligne.
 */
export const withExamples = (
  projects: readonly PortfolioProject[],
  images: readonly PortfolioImage[],
  titles: readonly string[],
): { projects: readonly PortfolioProject[]; isExample: boolean } => {
  if (projects.length > 0) return { projects, isExample: false };
  return {
    isExample: true,
    projects: GROUPS.map((group, index) => ({
      id: `example-${index + 1}`,
      title: titles[index] ?? "",
      role: "",
      year: "",
      place: "",
      description: "",
      links: [],
      images: group.flatMap((at) => images[at] ?? []),
    })),
  };
};
