import { api } from "@/app/store/api";
import { createAppAsyncThunk } from "@/app/store/create-app-thunk";
import { clearAllApplyDrafts } from "@/modules/candidate/applications/infra/storage/applyDraftStorage";
import { forgetThisDevice } from "@/modules/candidate/alerts/usecases/forget-device/forgetThisDevice";
import { getErrorState } from "@/shared/errors/getErrorState";

import { authLocalStorage } from "../../infra/storage/authLocalStorage";

/**
 * UC-006 : déconnecte ce téléphone. Les données locales sont effacées tout de
 * suite, même hors ligne ; si l'API est injoignable, la déconnexion est gardée
 * et envoyée au retour du réseau (`sendPendingLogOut`).
 */
export const logOutAsync = createAppAsyncThunk<void, void>(
  "auth/logOut",
  async (_arg, { dispatch, extra }) => {
    // UC-104 : la demande part avant la fermeture de la session, sans l'attendre.
    forgetThisDevice(extra.candidate.alerts);
    clearAllApplyDrafts();
    dispatch(api.util.resetApiState());
    authLocalStorage.setSignedIn(false);
    // UC-007a Q3 : la langue reste sur le téléphone, mais n'ira à aucun compte.
    authLocalStorage.setPendingUiLanguage(null);

    try {
      await extra.auth.authWriteGateway.logOut();
      authLocalStorage.setPendingLogOut(false);
    } catch (error: unknown) {
      if (getErrorState(error).kind === "network") {
        authLocalStorage.setPendingLogOut(true);
      }
    }
  },
);

/** Envoie une déconnexion restée en attente (au démarrage, avant toute requête). */
export const sendPendingLogOut = createAppAsyncThunk<void, void>(
  "auth/sendPendingLogOut",
  async (_arg, { extra }) => {
    if (!authLocalStorage.hasPendingLogOut()) return;

    try {
      await extra.auth.authWriteGateway.logOut();
      authLocalStorage.setPendingLogOut(false);
    } catch {
      // Toujours hors ligne : on réessaiera au prochain démarrage.
    }
  },
);
