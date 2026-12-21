import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { AddPhoneNumberCommand } from "./AddPhoneNumberCommand";

/**
 * UC-012 : vérifie le code ; le numéro devient celui du compte. Le profil et
 * le rappel de l'accueil relisent le compte.
 */
export const addPhoneNumberAsync = createAppAsyncThunk<
  void,
  AddPhoneNumberCommand
>("auth/addPhoneNumber", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.auth.authWriteGateway.addPhoneNumber(command),
    rejectWithValue,
  }),
);
