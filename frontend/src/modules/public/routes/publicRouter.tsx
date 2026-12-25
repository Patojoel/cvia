import type { RouteObject } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { AppLoader } from "@/components/feedback/Loaders";

import { createPublicPageLoader } from "../pages/infra/loaders/PublicPageLoaders";
import { PUBLIC_ROUTES } from "./publicRoutes";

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
];
