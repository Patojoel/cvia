import { redirect, type LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { redirectOf } from "../../models/siteAddress";
import { portfolioSiteApi } from "../api/portfolioSiteApi";

/** Précharge le site sans retarder son affichage. Aucune session n'est lue. */
export const createPortfolioSiteLoader =
  (store: AppStore): LoaderFunction =>
  ({ params }) => {
    const path = params.address && redirectOf(params.address, params.project);
    if (path) return redirect(path);
    if (params.address)
      store.dispatch(
        portfolioSiteApi.util.prefetch("getPortfolioSite", params.address, {
          force: false,
        }),
      );
    return null;
  };
