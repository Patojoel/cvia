import type { RouteObject } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { AppLoader } from "@/components/feedback/Loaders";

import { createPublicPageLoader } from "../pages/infra/loaders/PublicPageLoaders";
import { createPortfolioSiteLoader } from "../portfolio-site/infra/loaders/PortfolioSiteLoaders";
import { PORTFOLIO_ROUTES, PUBLIC_ROUTES } from "./publicRoutes";

/** Le site d'un candidat : un paquet à part, téléchargé par ses seuls visiteurs. */
const siteRoute = (store: AppStore, path: string): RouteObject => ({
  path,
  HydrateFallback: AppLoader,
  loader: createPortfolioSiteLoader(store),
  lazy: {
    Component: async () =>
      (await import("../portfolio-site/infra/ui/public-site/PublicSiteView"))
        .PublicSiteView,
  },
});

export const publicRoutes = (store: AppStore): RouteObject[] => [
  {
    path: PUBLIC_ROUTES.page,
    HydrateFallback: AppLoader,
    loader: createPublicPageLoader(store),
    lazy: {
      Component: async () =>
        (await import("../pages/infra/ui/public-page/PublicPageView"))
          .PublicPageView,
    },
  },
  siteRoute(store, PORTFOLIO_ROUTES.site),
  siteRoute(store, PORTFOLIO_ROUTES.project),
];
