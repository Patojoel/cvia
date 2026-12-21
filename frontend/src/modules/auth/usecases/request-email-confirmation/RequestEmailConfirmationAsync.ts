import { api } from "@/app/store/api";
import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import { normalizeEmail } from "../../models/email";
import type { RequestEmailConfirmationCommand } from "./RequestEmailConfirmationCommand";

/**
 * UC-008 : enregistre l'adresse, non vérifiée, et lui envoie un lien de
 * confirmation (A5). Le profil relit le compte pour l'afficher « en attente ».
 */
export const requestEmailConfirmationAsync = createAppAsyncThunk<
  void,
  RequestEmailConfirmationCommand
>("auth/requestEmailConfirmation", (command, { dispatch, extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.auth.authWriteGateway.requestEmailConfirmation({
      email: normalizeEmail(command.email),
    }),
    rejectWithValue,
    onSuccess: () => {
      dispatch(api.util.invalidateTags([{ type: "Session", id: "ME" }]));
    },
  }),
);
