import type { SavePortfolioProjectCommand } from "../save-portfolio-project/SavePortfolioProjectCommand";

/** Une photo choisie, pas encore partie ; son id vient du front. */
export interface ProjectPhoto {
  id: string;
  file: Blob;
}

export interface SubmitProjectCommand {
  project: SavePortfolioProjectCommand;
  intent: "add" | "edit";
  photos: ProjectPhoto[];
  /** Les photos en échec qui ne sont pas dans cet envoi. */
  otherFailed: number;
}
