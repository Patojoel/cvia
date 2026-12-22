import { API_BASE_URL } from "@/app/config/env";

import type { UiLanguage } from "../../../models/UiLanguage";
import { authApiRoutes } from "./auth-api-routes";

/**
 * Adresse de départ de la connexion Google (UC-004). C'est une navigation de
 * page, pas un appel `fetch` : l'API redirige vers Google, puis revient sur
 * `/app` (connecté) ou `/auth?error=<CODE>`.
 */
export const googleStartUrl = (params: {
  countryCode: string;
  uiLanguage: UiLanguage;
  termsVersion: string;
  referralCode?: string | null;
}): string => {
  const query = new URLSearchParams({
    country: params.countryCode,
    language: params.uiLanguage,
    termsVersion: params.termsVersion,
  });
  if (params.referralCode) query.set("referralCode", params.referralCode);

  return `${API_BASE_URL.replace(/\/+$/, "")}/${authApiRoutes.googleStart}?${query}`;
};

/**
 * UC-013 lier, UC-010 supprimer (compte sans numéro) : le compte connecté
 * repasse par Google. Le compte vient de la session, jamais de l'adresse ;
 * le retour se fait sur le profil, ou sur la connexion après une suppression.
 */
export const googleIntentUrl = (intent: "link" | "delete"): string =>
  `${API_BASE_URL.replace(/\/+$/, "")}/${authApiRoutes.googleStart}?${new URLSearchParams({ intent })}`;
