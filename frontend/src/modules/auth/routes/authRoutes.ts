/** Routes de l'authentification, hors de l'espace candidat. */
export const AUTH_ROUTES = {
  base: "/auth",
  /** UC-009 : lien envoyé par l'API (`Frontend:BaseUrl` + ce chemin). */
  emailConfirm: "/email/confirm",
} as const;
