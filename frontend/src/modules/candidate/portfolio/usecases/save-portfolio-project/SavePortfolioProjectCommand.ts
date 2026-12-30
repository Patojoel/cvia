/** UC-101 : ajouter ou modifier un projet ; son id vient du front (UUID v7). */
export interface SavePortfolioProjectCommand {
  projectId: string;
  title: string;
  role: string;
  year: string;
  place: string;
  description: string;
  links: string[];
}
