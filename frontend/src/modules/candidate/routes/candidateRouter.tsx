import { redirect, type RouteObject } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { AppLoader } from "@/components/feedback/Loaders";
import { crumbs, type AppCrumb } from "@/components/app-shell";
import { createRequireSessionLoader } from "@/modules/auth/infra/loaders/sessionLoaders";
import { createAlertsLoader } from "../alerts/infra/loaders/AlertsLoaders";
import {
  createApplicationLoader,
  createMyOffersLoader,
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
import { createJobSearchLoader } from "../job-searches/infra/loaders/JobSearchesLoaders";
import { createOfferLoader } from "../offers/infra/loaders/OffersLoaders";
import { createReferralLoader } from "../referral/infra/loaders/ReferralLoaders";
import {
  createPortfolioLoader,
  createPortfolioPageLoader,
} from "../portfolio/infra/loaders/PortfolioLoaders";
import { createGetApiStatusLoader } from "@/modules/system/status/infra/loaders/GetApiStatusLoader";

import { CandidateLayout } from "../layouts/CandidateLayout";
import { FirstCvShell } from "../layouts/FirstCvShell";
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
const profile: AppCrumb = {
  titleId: "nav.profile",
  href: candidatePaths.profile,
};
const alerts: AppCrumb = {
  titleId: "crumb.alerts",
  href: candidatePaths.alerts,
};
const newOffer: AppCrumb = {
  titleId: "nav.newOffer",
  href: candidatePaths.newOffer,
};
const applications: AppCrumb = {
  titleId: "nav.myOffers",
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
    HydrateFallback: AppLoader,
    // Toute page de l'espace exige une session (cookies HttpOnly, UC-005), puis l'identité (UC-038 R1).
    loader: createWelcomeGate(store, createRequireSessionLoader(store)),
    shouldRevalidate: revalidateWelcomeGate,
    children: [
      { element: <FirstCvShell />, children: firstCvRoutes(store) },
      { element: <CandidateLayout />, children: dashboardRoutes(store) },
    ],
  },
];

/** UC-038, UC-034 : la bienvenue, la création et l'import, dans leur propre cadre. */
const firstCvRoutes = (store: AppStore): RouteObject[] => [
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
    path: CANDIDATE_ROUTES.cvGuided,
    loader: createFirstCvLoader(store),
    lazy: {
      Component: async () =>
        (await import("../cvs/infra/ui/guided-page/FirstCvPageView"))
          .FirstCvPageView,
    },
  },
  {
    path: CANDIDATE_ROUTES.cvImport,
    loader: createGetMyCreditsLoader(store),
    lazy: {
      Component: async () =>
        (await import("../cvs/infra/ui/import-page/ImportPageView"))
          .ImportPageView,
    },
  },
  {
    path: CANDIDATE_ROUTES.aiJob,
    lazy: {
      Component: async () =>
        (await import("../cvs/infra/ui/ai-job-page/AiJobPageView"))
          .AiJobPageView,
    },
  },
  {
    path: CANDIDATE_ROUTES.cvImportReview,
    loader: createImportReviewLoader(store),
    lazy: {
      Component: async () =>
        (
          await import("../cvs/infra/ui/import-review-page/ImportReviewPageView")
        ).ImportReviewPageView,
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
  // UC-116 : créer son portfolio, une étape par écran.
  {
    path: CANDIDATE_ROUTES.portfolioCreate,
    loader: createPortfolioLoader(store),
    lazy: {
      Component: async () =>
        (await import("../portfolio/infra/ui/journey/PortfolioJourneyView"))
          .PortfolioJourneyView,
    },
  },
  // UC-114 : postuler est un parcours à finir, une étape par écran.
  {
    path: CANDIDATE_ROUTES.apply,
    loader: createOfferLoader(store),
    lazy: {
      Component: async () =>
        (await import("../applications/infra/ui/apply-page/ApplyPageView"))
          .ApplyPageView,
    },
  },
];

/** Le tableau de bord : barre latérale, onglets et fil d'Ariane (`AppShell`). */
const dashboardRoutes = (store: AppStore): RouteObject[] => [
  {
    index: true,
    loader: createGetApiStatusLoader(store),
    lazy: {
      Component: async () =>
        (await import("../home/infra/ui/home-page/HomePageView")).HomePageView,
    },
  },
  {
    path: CANDIDATE_ROUTES.cvs,
    loader: createTailoredCvsLoader(store),
    lazy: {
      Component: async () =>
        (await import("../cvs/infra/ui/tailored-cvs-page/TailoredCvsPageView"))
          .TailoredCvsPageView,
    },
  },
  {
    path: CANDIDATE_ROUTES.portfolio,
    handle: crumbs(cvs, page("crumb.portfolio")),
    loader: createPortfolioPageLoader(store),
    // Ouvrir ou fermer une fenêtre ne repose pas la question du parcours.
    shouldRevalidate: ({ currentUrl, nextUrl, defaultShouldRevalidate }) =>
      currentUrl.pathname !== nextUrl.pathname && defaultShouldRevalidate,
    lazy: {
      Component: async () =>
        (await import("../portfolio/infra/ui/page/PortfolioPageView"))
          .PortfolioPageView,
    },
  },
  // UC-117 R5 : les anciennes adresses.
  {
    path: CANDIDATE_ROUTES.portfolioOld,
    loader: () => redirect(candidatePaths.portfolio),
    element: null,
  },
  {
    path: CANDIDATE_ROUTES.tailoredCv,
    handle: crumbs(cvs, page("crumb.tailoredCv")),
    loader: createTailoredCvLoader(store),
    lazy: {
      Component: async () =>
        (await import("../cvs/infra/ui/tailored-cv-page/TailoredCvPageView"))
          .TailoredCvPageView,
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
        (await import("../cvs/infra/ui/cv-edit-page/TailoredCvEditPageView"))
          .TailoredCvEditPageView,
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
    path: CANDIDATE_ROUTES.findOffers,
    handle: crumbs(newOffer, page("crumb.findOffers")),
    loader: createGetMyCreditsLoader(store),
    lazy: {
      Component: async () =>
        (
          await import("../job-searches/infra/ui/search-form-page/SearchFormPageView")
        ).SearchFormPageView,
    },
  },
  {
    path: CANDIDATE_ROUTES.jobSearch,
    handle: crumbs(newOffer, page("crumb.findOffers")),
    loader: createJobSearchLoader(store),
    lazy: {
      Component: async () =>
        (await import("../job-searches/infra/ui/search-page/SearchPageView"))
          .SearchPageView,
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
    path: CANDIDATE_ROUTES.applications,
    loader: createMyOffersLoader(store),
    lazy: {
      Component: async () =>
        (
          await import("../applications/infra/ui/my-offers-page/MyOffersPageView")
        ).MyOffersPageView,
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
    path: CANDIDATE_ROUTES.referral,
    handle: crumbs(profile, page("crumb.referral")),
    loader: createReferralLoader(store),
    lazy: {
      Component: async () =>
        (await import("../referral/infra/ui/referral-page/ReferralPageView"))
          .ReferralPageView,
    },
  },
  {
    path: CANDIDATE_ROUTES.alerts,
    handle: crumbs(profile, page("crumb.alerts")),
    loader: createAlertsLoader(store),
    lazy: {
      Component: async () =>
        (await import("../alerts/infra/ui/alerts-page/AlertsPageView"))
          .AlertsPageView,
    },
  },
  {
    path: CANDIDATE_ROUTES.newAlert,
    handle: crumbs(profile, alerts, page("crumb.newAlert")),
    lazy: {
      Component: async () =>
        (await import("../alerts/infra/ui/alert-form-page/AlertFormPageView"))
          .AlertFormPageView,
    },
  },
  {
    path: CANDIDATE_ROUTES.alert,
    handle: crumbs(profile, alerts, page("crumb.editAlert")),
    lazy: {
      Component: async () =>
        (await import("../alerts/infra/ui/alert-form-page/AlertFormPageView"))
          .AlertFormPageView,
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
        (await import("../not-found/infra/ui/not-found-page/NotFoundPageView"))
          .NotFoundPageView,
    },
  },
];
