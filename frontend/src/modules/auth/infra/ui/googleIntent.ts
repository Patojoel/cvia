import { googleIntentUrl } from "../repo/api-routes/google-start-url";

/**
 * UC-013 lier, UC-010 supprimer sans numéro : une navigation de page vers
 * Google, pas un appel `fetch`. L'API revient sur le profil (ou sur la
 * connexion après une suppression).
 */
export const goToGoogle = (intent: "link" | "delete"): void => {
  window.location.assign(googleIntentUrl(intent));
};
