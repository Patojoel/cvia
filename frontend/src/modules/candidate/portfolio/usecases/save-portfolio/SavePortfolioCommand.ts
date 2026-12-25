import type { PortfolioTemplate } from "../../models/Portfolio";

/** UC-101 : le modèle et la présentation. */
export interface SavePortfolioCommand {
  template: PortfolioTemplate;
  intro: string;
}
