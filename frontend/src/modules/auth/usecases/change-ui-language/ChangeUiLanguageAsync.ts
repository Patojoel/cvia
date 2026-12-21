import { createAppAsyncThunk } from "@/app/store/create-app-thunk";
import { getErrorState, type ErrorKind } from "@/shared/errors/getErrorState";

import type { AuthWriteGateway } from "../../gateway/write/AuthWriteGateway";
import { authApi } from "../../infra/api/authApi";
import { authLocalStorage } from "../../infra/storage/authLocalStorage";
import type { ChangeUiLanguageCommand } from "./ChangeUiLanguageCommand";

/** Échecs passagers : le choix reste en attente et repart plus tard (UC-007a R7). */
const RETRYABLE: readonly ErrorKind[] = [
  "network",
  "conflict",
  "rateLimited",
  "server",
];

/**
 * Envoie le changement en attente, un seul envoi à la fois. Un choix fait
 * pendant l'envoi repart juste après : le dernier choix est toujours le
 * dernier reçu par l'API (R8). Rend `true` si un choix est parti.
 */
async function flushPendingUiLanguage(
  gateway: AuthWriteGateway,
): Promise<boolean> {
  for (;;) {
    const uiLanguage = authLocalStorage.getPendingUiLanguage();
    if (!uiLanguage) return false;

    // Plus de session sur ce téléphone : le choix reste local (Q1, Q3).
    if (!authLocalStorage.mayBeSignedIn()) {
      authLocalStorage.setPendingUiLanguage(null);
      return false;
    }

    try {
      await gateway.changeUiLanguage({ uiLanguage });
    } catch (error: unknown) {
      if (RETRYABLE.includes(getErrorState(error).kind)) return false;
      // 400, 401 (session terminée, Q1), 404 : inutile d'insister.
    }

    if (authLocalStorage.getPendingUiLanguage() === uiLanguage) {
      authLocalStorage.setPendingUiLanguage(null);
      return true;
    }
    // Un autre choix est arrivé pendant l'envoi : il part à son tour.
  }
}

let sending: Promise<boolean> | null = null;

/**
 * Envoie le changement de langue en attente (au lancement, au retour du
 * réseau). Rend `true` si un choix est parti : le compte se relit alors
 * (`authCacheInvalidations`).
 */
export const sendPendingUiLanguage = createAppAsyncThunk<boolean, void>(
  "auth/sendPendingUiLanguage",
  (_arg, { extra }) => {
    sending ??= flushPendingUiLanguage(extra.auth.authWriteGateway).finally(
      () => {
        sending = null;
      },
    );
    return sending;
  },
);

/**
 * UC-007a : l'écran a déjà changé de langue (R4, R6). Le choix est gardé en
 * attente, reporté dans le compte en cache (aucun retour en arrière à
 * l'affichage), puis envoyé tout de suite, ou au retour du réseau (R7).
 */
export const changeUiLanguageAsync = createAppAsyncThunk<
  void,
  ChangeUiLanguageCommand
>("auth/changeUiLanguage", async (command, { dispatch }) => {
  authLocalStorage.setPendingUiLanguage(command.uiLanguage);
  dispatch(
    authApi.util.updateQueryData("getMe", undefined, (me) => {
      me.uiLanguage = command.uiLanguage;
    }),
  );
  await dispatch(sendPendingUiLanguage());
});
