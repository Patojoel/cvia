import { useEffect } from "react";
import { useNavigate, useParams } from "react-router-dom";

import { isPageGone } from "@/modules/public/pages/models/PublicPage";

import { findProject } from "../../../models/PortfolioSite";
import {
  portfolioProjectPath,
  portfolioSitePath,
  siteTitle,
} from "../../../models/siteLinks";
import { addNoIndexMeta } from "../../../models/siteMeta";
import { useGetPortfolioSiteQuery } from "../../api/portfolioSiteApi";
import type { SiteNavigation } from "../site/navigation";

/** UC-110 : le site d'une adresse et la page d'un de ses projets, sans compte. */
export function usePublicSite() {
  // 1. Contexte
  const { address = "", project: slug } = useParams();
  const navigate = useNavigate();

  // 4. Lectures
  const query = useGetPortfolioSiteQuery(address);

  // 5. Dérivées
  const site = query.isError ? undefined : query.data;
  const project = site && slug ? findProject(site.projects, slug) : null;
  const title = site
    ? project
      ? siteTitle(project.title, site.identity.fullName)
      : siteTitle(site.identity.fullName, site.identity.headline)
    : null;
  const isGone = query.isError && isPageGone(query.error as { kind?: string });
  // Une adresse vide ne doit pas entrer dans les moteurs de recherche non plus.
  const isHidden = isGone || site?.isListed === false;

  // Parler à l'extérieur : le titre, les moteurs de recherche, le haut de page.
  useEffect(() => {
    if (!title) return;
    const previous = document.title;
    document.title = title;
    return () => {
      document.title = previous;
    };
  }, [title]);
  useEffect(() => {
    if (isHidden) return addNoIndexMeta<HTMLMetaElement>(document);
  }, [isHidden]);
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [address, slug]);

  const navigation: SiteNavigation = {
    homeHref: portfolioSitePath(address),
    projectHref: (next) => portfolioProjectPath(address, next),
    onOpenHome: () => void navigate(portfolioSitePath(address)),
    onOpenProject: (next) => void navigate(portfolioProjectPath(address, next)),
  };

  // 7. Contrat rendu à la vue
  return {
    site,
    slug: slug ?? null,
    /** Un projet retiré ou renommé : retour à l'accueil du site. */
    isUnknownProject: !!site && slug !== undefined && !project,
    homeHref: navigation.homeHref,
    navigation,
    isLoading: query.isLoading,
    isGone,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
  };
}

export type PublicSiteBehavior = ReturnType<typeof usePublicSite>;
