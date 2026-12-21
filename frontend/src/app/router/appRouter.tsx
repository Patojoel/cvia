import { createBrowserRouter, Navigate } from "react-router-dom";

import { authRoutes } from "@/modules/auth/routes/authRouter";
import { candidateRoutes } from "@/modules/candidate/routes/candidateRouter";

import type { AppStore } from "../store/create-store";
import { APP_ROUTES } from "./appRoutes";

export const AppRouter = ({ store }: { store: AppStore }) =>
  createBrowserRouter([
    {
      path: APP_ROUTES.base,
      element: <Navigate to={APP_ROUTES.candidate} replace />,
    },

    // Connexion et inscription (aperçu sans API pour l'instant)
    ...authRoutes(store),

    // Espace candidat
    ...candidateRoutes(store),

    // Espace administration : à ajouter avec le module Admin (phase 3 du PRD).

    {
      path: "*",
      element: <Navigate to={APP_ROUTES.candidate} replace />,
    },
  ]);
