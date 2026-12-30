import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { deletePortfolioProjectAsync } from "../../usecases/delete-portfolio-project/DeletePortfolioProjectAsync";
import { publishSiteAsync } from "../../usecases/publish-site/PublishSiteAsync";
import { savePortfolioAsync } from "../../usecases/save-portfolio/SavePortfolioAsync";
import { projectSubmitted } from "../../usecases/submit-project/SubmitProjectAsync";
import { unpublishSiteAsync } from "../../usecases/unpublish-site/UnpublishSiteAsync";

const STYLE_AND_TEXTS = {
  style: "success.portfolioStyleSaved",
  texts: "success.portfolioTextsSaved",
  journey: null,
} as const;
const SITE = {
  publish: "success.portfolioOnline",
  settings: "success.portfolioAddressSaved",
  journey: null,
} as const;

/**
 * UC-117 R4 : chaque action réussie s'annonce, sauf dans le parcours guidé, où
 * l'écran suivant la montre déjà.
 */
export const portfolioSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(savePortfolioAsync, ({ intent }) => STYLE_AND_TEXTS[intent]),
  announceWhen({ fulfilled: projectSubmitted }, ({ intent }) =>
    intent === "add"
      ? "success.portfolioProjectAdded"
      : "success.portfolioProjectSaved",
  ),
  announceWhen(deletePortfolioProjectAsync, "success.portfolioProjectRemoved"),
  announceWhen(publishSiteAsync, ({ intent }) => SITE[intent]),
  announceWhen(unpublishSiteAsync, "success.portfolioOffline"),
];
