import { api } from "@/app/store/api";
import { clearAllApplyDrafts } from "@/modules/candidate/applications/infra/storage/applyDraftStorage";
import { forgetThisDevice } from "@/modules/candidate/alerts/usecases/forget-device/forgetThisDevice";
import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import { authLocalStorage } from "../../infra/storage/authLocalStorage";
import type { DeleteAccountCommand } from "./DeleteAccountCommand";
import type { DeleteAccountResponse } from "./DeleteAccountResponse";

/**
 * UC-010 : sans retour. Le compte est bloqué tout de suite et l'API efface les
 * cookies de session ; ce téléphone oublie aussitôt le compte, comme après une
 * déconnexion (UC-006).
 */
export const deleteAccountAsync = createAppAsyncThunk<
  DeleteAccountResponse,
  DeleteAccountCommand
>("auth/deleteAccount", (command, { dispatch, extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.auth.authWriteGateway.deleteAccount(command),
    rejectWithValue,
    onSuccess: () => {
      // La session est déjà close : seul le navigateur est désabonné.
      forgetThisDevice(extra.candidate.alerts, { notifyApi: false });
      clearAllApplyDrafts();
      dispatch(api.util.resetApiState());
      authLocalStorage.setSignedIn(false);
      authLocalStorage.setPendingUiLanguage(null);
    },
  }),
);
