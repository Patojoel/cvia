import { redirect, type LoaderFunction } from "react-router-dom";

import { api } from "@/app/store/api";
import type { AppStore } from "@/app/store/create-store";
import { CANDIDATE_ROUTES } from "@/modules/candidate/routes/candidateRoutes";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { sendPendingUiLanguage } from "../../usecases/change-ui-language/ChangeUiLanguageAsync";
import { sendPendingLogOut } from "../../usecases/log-out/LogOutAsync";
import { AUTH_ROUTES } from "../../routes/authRoutes";
import { authApi } from "../api/authApi";
import { authLocalStorage } from "../storage/authLocalStorage";

/** Lit le compte connecté (`GET /me`, renouvellement de session compris). */
async function readSession(store: AppStore) {
  await store.dispatch(sendPendingLogOut());
  if (!authLocalStorage.mayBeSignedIn()) return "signedOut" as const;
  // UC-007a R7 : avant GET /me, pour qu'un compte encore ancien ne remette pas l'ancienne langue.
  await store.dispatch(sendPendingUiLanguage());

  const request = store.dispatch(authApi.endpoints.getMe.initiate());
  try {
    await request.unwrap();
    return "signedIn" as const;
  } catch (error: unknown) {
    const kind = (error as ErrorState | undefined)?.kind;
    // Hors ligne ou API injoignable : on laisse entrer, l'écran dira ce qui manque.
    if (kind !== "unauthorized") return "unknown" as const;
    authLocalStorage.setSignedIn(false);
    // Un autre compte peut se connecter dans le même onglet : rien ne lui reste de celui-ci.
    store.dispatch(api.util.resetApiState());
    return "signedOut" as const;
  } finally {
    request.unsubscribe();
  }
}

/** Espace candidat : sans session, retour à l'écran de connexion (brouillons gardés). */
export const createRequireSessionLoader =
  (store: AppStore): LoaderFunction =>
  async () =>
    (await readSession(store)) === "signedOut"
      ? redirect(AUTH_ROUTES.base)
      : null;

/**
 * Écran de connexion : déjà connecté, on ouvre l'espace. Retient aussi le code
 * d'un lien de parrainage (`/auth?ref=AWA123`, UC-001 R8).
 */
export const createAuthPageLoader =
  (store: AppStore): LoaderFunction =>
  async ({ request }) => {
    const url = new URL(request.url);
    const referralCode = url.searchParams.get("ref");
    if (referralCode) authLocalStorage.rememberReferralCode(referralCode);

    return (await readSession(store)) === "signedIn"
      ? redirect(CANDIDATE_ROUTES.base)
      : null;
  };
