import { redirect, type LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { candidatePaths } from "../../../routes/candidateRoutes";
import { portfolioEntry } from "../../models/portfolioJourney";
import { portfolioApi } from "../api/portfolioApi";

/** Précharge le portfolio sans retarder l'affichage du parcours. */
export const createPortfolioLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(
      portfolioApi.util.prefetch("getMyPortfolio", undefined, {
        force: false,
      }),
    );
    return null;
  };

/**
 * UC-116 R1 : « Mon portfolio » attend de savoir avant de s'afficher, pour ne pas
 * clignoter avant le parcours guidé. Sans réponse, la page dit l'erreur.
 */
export const createPortfolioPageLoader =
  (store: AppStore): LoaderFunction =>
  async () => {
    const query = store.dispatch(
      portfolioApi.endpoints.getMyPortfolio.initiate(),
    );
    try {
      const portfolio = await query.unwrap();
      return portfolioEntry(portfolio) === "guided"
        ? redirect(candidatePaths.portfolioCreate())
        : null;
    } catch {
      return null;
    } finally {
      query.unsubscribe();
    }
  };
