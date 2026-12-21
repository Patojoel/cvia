import type { RouteObject } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { createAuthPageLoader } from "../infra/loaders/sessionLoaders";
import { AUTH_ROUTES } from "./authRoutes";

/** Route paresseuse : l'écran de connexion a son propre fichier JS. */
export const authRoutes = (store: AppStore): RouteObject[] => [
  {
    path: AUTH_ROUTES.base,
    loader: createAuthPageLoader(store),
    lazy: {
      Component: async () => (await import("../infra/ui/AuthView")).AuthView,
    },
  },
];
