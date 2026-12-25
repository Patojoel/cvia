import {
  CoinsIcon,
  FilesIcon,
  FileTextIcon,
  HouseIcon,
  PlusIcon,
  SendIcon,
  ShieldIcon,
  UserIcon,
} from "lucide-react";

import { APP_ROUTES } from "@/app/router/appRoutes";
import type { AppShellConfig } from "@/components/app-shell";

import { CANDIDATE_ROUTES } from "../routes/candidateRoutes";

const at = (path: string) => `${CANDIDATE_ROUTES.base}/${path}`;

/**
 * Navigation de l'espace candidat (PRD §11) : Accueil, Mes CV (les CV adaptés),
 * + Nouvelle offre, Candidatures, Profil en onglets. « CV global » et
 * « Crédits » sont dans la barre latérale sur ordinateur ; sur mobile, le CV
 * global s'ouvre depuis l'accueil et « Mes CV », les crédits depuis le solde de
 * l'accueil et le profil.
 * « Nouvelle offre » est l'action principale.
 */
export const candidateNavigation: AppShellConfig = {
  brandId: "app.name",
  homeHref: CANDIDATE_ROUTES.base,
  mobileMenu: false,
  entryHrefs: [at(CANDIDATE_ROUTES.welcome), at(CANDIDATE_ROUTES.cvGuided)],
  navigation: [
    {
      links: [
        {
          titleId: "nav.home",
          href: CANDIDATE_ROUTES.base,
          icon: HouseIcon,
          tab: true,
          preload: () => import("../home/infra/ui/home-page/HomePageView"),
        },
        {
          titleId: "nav.globalCv",
          href: at(CANDIDATE_ROUTES.globalCv),
          icon: FileTextIcon,
          preload: () =>
            import("../cvs/infra/ui/global-cv-page/GlobalCvPageView"),
        },
        {
          titleId: "nav.cvs",
          href: at(CANDIDATE_ROUTES.cvs),
          icon: FilesIcon,
          tab: true,
          preload: () =>
            import("../cvs/infra/ui/tailored-cvs-page/TailoredCvsPageView"),
        },
        {
          titleId: "nav.newOffer",
          href: at(CANDIDATE_ROUTES.newOffer),
          icon: PlusIcon,
          tab: true,
          featured: true,
          preload: () =>
            import("../offers/infra/ui/new-offer-page/NewOfferPageView"),
        },
        {
          titleId: "nav.applications",
          tabTitleId: "nav.applicationsTab",
          href: at(CANDIDATE_ROUTES.applications),
          icon: SendIcon,
          tab: true,
          preload: () =>
            import("../applications/infra/ui/applications-page/ApplicationsPageView"),
        },
        {
          titleId: "nav.credits",
          href: at(CANDIDATE_ROUTES.credits),
          icon: CoinsIcon,
          preload: () =>
            import("../credits/infra/ui/credits-page/CreditsPageView"),
        },
        {
          titleId: "nav.profile",
          href: at(CANDIDATE_ROUTES.profile),
          icon: UserIcon,
          tab: true,
          preload: () =>
            import("../profile/infra/ui/profile-page/ProfilePageView"),
        },
      ],
    },
  ],
};

const CREDITS_HREF = at(CANDIDATE_ROUTES.credits);

/**
 * Le solde de crédits en pastille sur le lien « Crédits » de la barre
 * latérale ; sans solde connu (chargement, erreur), pas de pastille.
 */
export const withCreditsBadge = (
  config: AppShellConfig,
  badge: string | undefined,
): AppShellConfig => ({
  ...config,
  navigation: config.navigation.map((group) => ({
    ...group,
    links: group.links.map((link) =>
      link.href === CREDITS_HREF ? { ...link, badge } : link,
    ),
  })),
});

/**
 * UC-072 R1 : l'entrée « Administration » seulement pour un compte admin, dans
 * la barre latérale (sur téléphone, elle est aussi dans le profil).
 */
export const withAdminLink = (
  config: AppShellConfig,
  isAdmin: boolean,
): AppShellConfig =>
  isAdmin
    ? {
        ...config,
        navigation: [
          ...config.navigation,
          {
            links: [
              {
                titleId: "nav.admin",
                href: APP_ROUTES.admin,
                icon: ShieldIcon,
              },
            ],
          },
        ],
      }
    : config;
