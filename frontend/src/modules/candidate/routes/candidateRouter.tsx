import type { RouteObject } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { createRequireSessionLoader } from "@/modules/auth/infra/loaders/sessionLoaders";
import { createGetMyCreditsLoader } from "../credits/infra/loaders/GetMyCreditsLoader";
import { createGetApiStatusLoader } from "@/modules/system/status/infra/loaders/GetApiStatusLoader";

import { CandidateLayout } from "../layouts/CandidateLayout";
import { CANDIDATE_ROUTES } from "./candidateRoutes";

/**
 * Routes de l'espace candidat, toutes paresseuses (un fichier JS par écran).
 * Chaque module branchera son loader de préchargement, comme l'accueil.
 */
export const candidateRoutes = (store: AppStore): RouteObject[] => [
  {
    path: CANDIDATE_ROUTES.base,
    element: <CandidateLayout />,
    // Toute page de l'espace exige une session (cookies HttpOnly, UC-005).
    loader: createRequireSessionLoader(store),
    children: [
      {
        index: true,
        loader: createGetApiStatusLoader(store),
        lazy: {
          Component: async () =>
            (await import("../home/infra/ui/home-page/HomePageView"))
              .HomePageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvs,
        lazy: {
          Component: async () =>
            (await import("../cvs/infra/ui/cvs-page/CvsPageView")).CvsPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.newOffer,
        lazy: {
          Component: async () =>
            (await import("../offers/infra/ui/new-offer-page/NewOfferPageView"))
              .NewOfferPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.credits,
        loader: createGetMyCreditsLoader(store),
        lazy: {
          Component: async () =>
            (await import("../credits/infra/ui/credits-page/CreditsPageView"))
              .CreditsPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.payPack,
        lazy: {
          Component: async () =>
            (await import("../credits/infra/ui/pay-pack-page/PayPackPageView"))
              .PayPackPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.payment,
        lazy: {
          Component: async () =>
            (
              await import("../credits/infra/ui/payment-status-page/PaymentStatusPageView")
            ).PaymentStatusPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.profile,
        lazy: {
          Component: async () =>
            (await import("../profile/infra/ui/profile-page/ProfilePageView"))
              .ProfilePageView,
        },
      },
      {
        path: "*",
        lazy: {
          Component: async () =>
            (
              await import("../not-found/infra/ui/not-found-page/NotFoundPageView")
            ).NotFoundPageView,
        },
      },
    ],
  },
];
