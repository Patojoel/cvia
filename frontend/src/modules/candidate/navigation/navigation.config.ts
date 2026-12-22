import {
  CoinsIcon,
  FilesIcon,
  FileTextIcon,
  HouseIcon,
  PlusIcon,
  UserIcon,
} from "lucide-react";

import type { AppShellConfig } from "@/components/app-shell";

import { CANDIDATE_ROUTES } from "../routes/candidateRoutes";

const at = (path: string) => `${CANDIDATE_ROUTES.base}/${path}`;

/**
 * Navigation de l'espace candidat (PRD §11) : Accueil, Mes CV (les CV adaptés),
 * + Nouvelle offre, Crédits, Profil en onglets ; « CV global » dans la barre
 * latérale (et le menu sur mobile). « Nouvelle offre » est l'action principale.
 */
export const candidateNavigation: AppShellConfig = {
  brandId: "app.name",
  homeHref: CANDIDATE_ROUTES.base,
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
      ],
    },
    {
      labelId: "nav.group.applications",
      links: [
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
      ],
    },
    {
      labelId: "nav.group.account",
      links: [
        {
          titleId: "nav.credits",
          href: at(CANDIDATE_ROUTES.credits),
          icon: CoinsIcon,
          tab: true,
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
