import type { SiteLook } from "../../models/Portfolio";

/** UC-117 : l'allure et les textes du portfolio. */
export interface SavePortfolioCommand extends SiteLook {
  headline: string;
  intro: string;
  /**
   * Ce que le candidat vient de changer, pour l'annonce ; jamais envoyé à l'API.
   * `journey` : l'étape Style du parcours guidé, qui ne s'annonce pas.
   */
  intent: "style" | "texts" | "journey";
}
