import { createBrowserRouter, Navigate } from "react-router-dom";

import { AppLoader } from "@/components/feedback/Loaders";
import { authRoutes } from "@/modules/auth/routes/authRouter";
import { candidateRoutes } from "@/modules/candidate/routes/candidateRouter";
import { publicRoutes } from "@/modules/public/routes/publicRouter";

import type { AppStore } from "../store/create-store";
import { APP_ROUTES } from "./appRoutes";

const isAdminPath = (path: string) =>
  path === APP_ROUTES.admin || path.startsWith(`${APP_ROUTES.admin}/`);

export const AppRouter = ({ store }: { store: AppStore }) =>
  createBrowserRouter(
    [
      {
        // La mascotte pendant qu'on télécharge les routes d'une adresse admin
        // ouverte directement : aucune route ne la porte encore.
        HydrateFallback: AppLoader,
        children: [
          {
            path: APP_ROUTES.base,
            element: <Navigate to={APP_ROUTES.candidate} replace />,
          },

          // Connexion et inscription (aperçu sans API pour l'instant)
          ...authRoutes(store),

          // UC-100 : la page publique, sans compte.
          ...publicRoutes(store),

          // Espace candidat
          ...candidateRoutes(store),

          {
            path: "*",
            element: <Navigate to={APP_ROUTES.candidate} replace />,
          },
        ],
      },
    ],
    {
      // L'espace admin n'est téléchargé, routes comprises, qu'à sa première ouverture.
      async patchRoutesOnNavigation({ path, patch }) {
        if (!isAdminPath(path)) return;
        const { adminRoutes } =
          await import("@/modules/admin/routes/adminRouter");
        patch(null, adminRoutes(store));
      },
    },
  );
