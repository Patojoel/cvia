import type { RouteObject } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { crumbs, type AppCrumb } from "@/components/app-shell";
import { createRequireSessionLoader } from "@/modules/auth/infra/loaders/sessionLoaders";
import {
  createApplicationLoader,
  createApplicationsLoader,
} from "../applications/infra/loaders/ApplicationsLoaders";
import { createGetMyCreditsLoader } from "../credits/infra/loaders/GetMyCreditsLoader";
import {
  createCvEditLoader,
  createCoverLetterLoader,
  createCvsLoader,
  createTailoredCvLoader,
  createTailoredCvsLoader,
} from "../cvs/infra/loaders/CvsLoaders";
import {
  createFirstCvLoader,
  createImportReviewLoader,
  createWelcomeGate,
  createWelcomeLoader,
  revalidateWelcomeGate,
} from "../cvs/infra/loaders/FirstCvLoaders";
import {
  createLayoutLoader,
  createPhotoLoader,
} from "../documents/infra/loaders/DocumentsLoaders";
import { createOfferLoader } from "../offers/infra/loaders/OffersLoaders";
import { createGetApiStatusLoader } from "@/modules/system/status/infra/loaders/GetApiStatusLoader";

import { CandidateLayout } from "../layouts/CandidateLayout";
import { CANDIDATE_ROUTES, candidatePaths } from "./candidateRoutes";

// Maillons parents du fil d'Ariane ; la page courante n'a pas de lien.
const globalCv: AppCrumb = {
  titleId: "nav.globalCv",
  href: candidatePaths.globalCv,
};
const layout: AppCrumb = {
  titleId: "crumb.layout",
  href: candidatePaths.cvLayout,
};
const photo: AppCrumb = {
  titleId: "crumb.photo",
  href: candidatePaths.cvPhotoEdit,
};
const retouch: AppCrumb = {
  titleId: "crumb.retouch",
  href: candidatePaths.cvRetouch,
};
const credits: AppCrumb = {
  titleId: "nav.credits",
  href: candidatePaths.credits,
};
const newOffer: AppCrumb = {
  titleId: "nav.newOffer",
  href: candidatePaths.newOffer,
};
const applications: AppCrumb = {
  titleId: "nav.applications",
  href: candidatePaths.applications,
};
const cvs: AppCrumb = { titleId: "nav.cvs", href: candidatePaths.cvs };
const offer: AppCrumb = {
  titleId: "crumb.offer",
  href: `${CANDIDATE_ROUTES.base}/${CANDIDATE_ROUTES.offer}`,
};
const tailoredCv: AppCrumb = {
  titleId: "crumb.tailoredCv",
  href: `${CANDIDATE_ROUTES.base}/${CANDIDATE_ROUTES.tailoredCv}`,
};
const page = (titleId: AppCrumb["titleId"]): AppCrumb => ({ titleId });

/**
 * Routes de l'espace candidat, toutes paresseuses (un fichier JS par écran).
 * Chaque module branchera son loader de préchargement, comme l'accueil.
 */
export const candidateRoutes = (store: AppStore): RouteObject[] => [
  {
    path: CANDIDATE_ROUTES.base,
    element: <CandidateLayout />,
    // Toute page de l'espace exige une session (cookies HttpOnly, UC-005), puis l'identité (UC-038 R1).
    loader: createWelcomeGate(store, createRequireSessionLoader(store)),
    shouldRevalidate: revalidateWelcomeGate,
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
        path: CANDIDATE_ROUTES.welcome,
        loader: createWelcomeLoader(store),
        lazy: {
          Component: async () =>
            (await import("../cvs/infra/ui/welcome-page/WelcomePageView"))
              .WelcomePageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvs,
        loader: createTailoredCvsLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../cvs/infra/ui/tailored-cvs-page/TailoredCvsPageView")
            ).TailoredCvsPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.tailoredCv,
        handle: crumbs(cvs, page("crumb.tailoredCv")),
        loader: createTailoredCvLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../cvs/infra/ui/tailored-cv-page/TailoredCvPageView")
            ).TailoredCvPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.tailoredCvChanges,
        handle: crumbs(cvs, tailoredCv, page("crumb.tailoringChanges")),
        loader: createTailoredCvLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../cvs/infra/ui/tailoring-changes-page/TailoringChangesPageView")
            ).TailoringChangesPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.tailoredCvEdit,
        handle: crumbs(cvs, page("crumb.tailoredEdit")),
        loader: createTailoredCvLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../cvs/infra/ui/cv-edit-page/TailoredCvEditPageView")
            ).TailoredCvEditPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.tailoredCvLetter,
        handle: crumbs(cvs, page("crumb.letter")),
        loader: createCoverLetterLoader(store),
        lazy: {
          Component: async () =>
            (await import("../cvs/infra/ui/letter-page/LetterPageView"))
              .LetterPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.globalCv,
        loader: createCvsLoader(store),
        lazy: {
          Component: async () =>
            (await import("../cvs/infra/ui/global-cv-page/GlobalCvPageView"))
              .GlobalCvPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvGuided,
        handle: crumbs(globalCv, page("crumb.guided")),
        loader: createFirstCvLoader(store),
        lazy: {
          Component: async () =>
            (await import("../cvs/infra/ui/guided-page/FirstCvPageView"))
              .FirstCvPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvReady,
        loader: createCvsLoader(store),
        lazy: {
          Component: async () =>
            (await import("../cvs/infra/ui/cv-ready-page/CvReadyPageView"))
              .CvReadyPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvImport,
        handle: crumbs(globalCv, page("crumb.import")),
        loader: createGetMyCreditsLoader(store),
        lazy: {
          Component: async () =>
            (await import("../cvs/infra/ui/import-page/ImportPageView"))
              .ImportPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvImportReview,
        handle: crumbs(
          globalCv,
          { titleId: "crumb.import", href: candidatePaths.cvImport },
          page("crumb.importReview"),
        ),
        loader: createImportReviewLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../cvs/infra/ui/import-review-page/ImportReviewPageView")
            ).ImportReviewPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.aiJob,
        handle: crumbs(globalCv, page("crumb.aiJob")),
        lazy: {
          Component: async () =>
            (await import("../cvs/infra/ui/ai-job-page/AiJobPageView"))
              .AiJobPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvPhotoEdit,
        handle: crumbs(globalCv, layout, page("crumb.photo")),
        loader: createPhotoLoader(store),
        lazy: {
          Component: async () =>
            (await import("../documents/infra/ui/photo-page/PhotoPageView"))
              .PhotoPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvRetouch,
        handle: crumbs(globalCv, layout, photo, page("crumb.retouch")),
        loader: createPhotoLoader(store),
        lazy: {
          Component: async () =>
            (await import("../documents/infra/ui/retouch-page/RetouchPageView"))
              .RetouchPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvRetouchResult,
        handle: crumbs(
          globalCv,
          layout,
          photo,
          retouch,
          page("crumb.retouchResult"),
        ),
        loader: createPhotoLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../documents/infra/ui/retouch-result-page/RetouchResultPageView")
            ).RetouchResultPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvEdit,
        handle: crumbs(globalCv, page("crumb.edit")),
        loader: createCvEditLoader(store),
        lazy: {
          Component: async () =>
            (await import("../cvs/infra/ui/cv-edit-page/CvEditPageView"))
              .CvEditPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.cvLayout,
        handle: crumbs(globalCv, page("crumb.layout")),
        loader: createLayoutLoader(store),
        lazy: {
          Component: async () =>
            (await import("../documents/infra/ui/layout-page/LayoutPageView"))
              .LayoutPageView,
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
        path: CANDIDATE_ROUTES.offer,
        handle: crumbs(newOffer, page("crumb.offer")),
        loader: createOfferLoader(store),
        lazy: {
          Component: async () =>
            (await import("../offers/infra/ui/offer-page/OfferPageView"))
              .OfferPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.offerQuestions,
        handle: crumbs(newOffer, offer, page("crumb.offerQuestions")),
        loader: createOfferLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../cvs/infra/ui/offer-questions-page/OfferQuestionsPageView")
            ).OfferQuestionsPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.apply,
        handle: crumbs(newOffer, page("crumb.apply")),
        loader: createOfferLoader(store),
        lazy: {
          Component: async () =>
            (await import("../applications/infra/ui/apply-page/ApplyPageView"))
              .ApplyPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.applications,
        loader: createApplicationsLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../applications/infra/ui/applications-page/ApplicationsPageView")
            ).ApplicationsPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.application,
        handle: crumbs(applications, page("crumb.application")),
        loader: createApplicationLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../applications/infra/ui/application-page/ApplicationPageView")
            ).ApplicationPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.applicationSent,
        handle: crumbs(applications, page("crumb.applicationSent")),
        loader: createApplicationLoader(store),
        lazy: {
          Component: async () =>
            (await import("../applications/infra/ui/sent-page/SentPageView"))
              .SentPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.applicationFollowUp,
        handle: crumbs(applications, page("crumb.followUp")),
        loader: createApplicationLoader(store),
        lazy: {
          Component: async () =>
            (
              await import("../applications/infra/ui/follow-up-page/FollowUpPageView")
            ).FollowUpPageView,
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
        handle: crumbs(credits, page("crumb.payPack")),
        lazy: {
          Component: async () =>
            (await import("../credits/infra/ui/pay-pack-page/PayPackPageView"))
              .PayPackPageView,
        },
      },
      {
        path: CANDIDATE_ROUTES.payment,
        handle: crumbs(credits, page("crumb.payment")),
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
