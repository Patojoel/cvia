import { invalidateWhen } from "@/app/store/invalidate-when";

import type { ProjectDescription } from "../../models/ProjectDescription";
import { addPortfolioImageAsync } from "../../usecases/add-portfolio-image/AddPortfolioImageAsync";
import { deletePortfolioImageAsync } from "../../usecases/delete-portfolio-image/DeletePortfolioImageAsync";
import { deletePortfolioProjectAsync } from "../../usecases/delete-portfolio-project/DeletePortfolioProjectAsync";
import { requestProjectDescriptionAsync } from "../../usecases/request-project-description/RequestProjectDescriptionAsync";
import { savePortfolioAsync } from "../../usecases/save-portfolio/SavePortfolioAsync";
import { savePortfolioProjectAsync } from "../../usecases/save-portfolio-project/SavePortfolioProjectAsync";
import { portfolioApi } from "./portfolioApi";

const PORTFOLIO = { type: "Portfolio" as const, id: "MINE" };
const MY_CREDITS = { type: "Credits" as const, id: "MINE" };

export const portfolioCacheInvalidations = [
  invalidateWhen(savePortfolioAsync, [PORTFOLIO]),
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
