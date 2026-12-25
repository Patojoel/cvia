import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { portfolioApi } from "../api/portfolioApi";

/** Précharge le portfolio sans retarder l'affichage de l'écran. */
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
