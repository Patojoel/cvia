/** UC-100 : la page publique, hors de l'espace candidat et sans session. */
export const PUBLIC_ROUTES = { page: "/p/:token" } as const;

/** UC-110 : le site d'un candidat et la page d'un de ses projets, sans session. */
export const PORTFOLIO_ROUTES = {
  site: "/portfolio/:address",
  project: "/portfolio/:address/:project",
} as const;
