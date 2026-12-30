import {
  invalidateOnRefusal,
  invalidateWhen,
} from "@/app/store/invalidate-when";
import { createGlobalCvAsync } from "@/modules/candidate/cvs/usecases/create-global-cv/CreateGlobalCvAsync";
import { deleteGlobalCvAsync } from "@/modules/candidate/cvs/usecases/delete-global-cv/DeleteGlobalCvAsync";
import { editGlobalCvAsync } from "@/modules/candidate/cvs/usecases/edit-global-cv/EditGlobalCvAsync";

import type { ProjectDescription } from "../../models/ProjectDescription";
import { addPortfolioImageAsync } from "../../usecases/add-portfolio-image/AddPortfolioImageAsync";
import { deletePortfolioImageAsync } from "../../usecases/delete-portfolio-image/DeletePortfolioImageAsync";
import { deletePortfolioProjectAsync } from "../../usecases/delete-portfolio-project/DeletePortfolioProjectAsync";
import { publishSiteAsync } from "../../usecases/publish-site/PublishSiteAsync";
import { requestProjectDescriptionAsync } from "../../usecases/request-project-description/RequestProjectDescriptionAsync";
import { savePortfolioAsync } from "../../usecases/save-portfolio/SavePortfolioAsync";
import { savePortfolioProjectAsync } from "../../usecases/save-portfolio-project/SavePortfolioProjectAsync";
import { unpublishSiteAsync } from "../../usecases/unpublish-site/UnpublishSiteAsync";
import { portfolioApi } from "./portfolioApi";

const PORTFOLIO = { type: "Portfolio" as const, id: "MINE" };
const ADDRESS = { type: "PortfolioAddress" as const, id: "CHECK" };
const MY_CREDITS = { type: "Credits" as const, id: "MINE" };

export const portfolioCacheInvalidations = [
  invalidateWhen(savePortfolioAsync, [PORTFOLIO]),
  invalidateWhen(publishSiteAsync, [PORTFOLIO, ADDRESS]),
  invalidateWhen(unpublishSiteAsync, [PORTFOLIO]),
  // Prise entre-temps : la vérification affichée est périmée.
  invalidateOnRefusal(
    publishSiteAsync,
    [ADDRESS],
    (error) => error.code === "PORTFOLIO_ADDRESS_TAKEN",
  ),
  // L'adresse proposée vient du nom du CV ; supprimer le CV ferme le site (UC-110 R7).
  invalidateWhen(createGlobalCvAsync, [PORTFOLIO]),
  invalidateWhen(editGlobalCvAsync, [PORTFOLIO]),
  invalidateWhen(deleteGlobalCvAsync, [PORTFOLIO]),
  invalidateWhen(savePortfolioProjectAsync, [PORTFOLIO]),
  invalidateWhen(deletePortfolioProjectAsync, [PORTFOLIO]),
  invalidateWhen(addPortfolioImageAsync, [PORTFOLIO]),
  invalidateWhen(deletePortfolioImageAsync, [PORTFOLIO]),
  // UC-102 R1 : le crédit est réservé, puis rendu si l'écriture échoue.
  invalidateWhen(requestProjectDescriptionAsync, [MY_CREDITS]),
  invalidateWhen<ProjectDescription>(
    {
      fulfilled: {
        match: portfolioApi.endpoints.getMyProjectDescription.matchFulfilled,
      },
    },
    [MY_CREDITS],
    (description) => description.status === "failed",
  ),
];
