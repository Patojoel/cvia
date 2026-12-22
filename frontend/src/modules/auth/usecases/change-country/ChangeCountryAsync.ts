import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ChangeCountryCommand } from "./ChangeCountryCommand";

/**
 * UC-007b : le numéro et le solde restent ; packs, prix et moyens de paiement
 * suivent le nouveau pays (relus par les invalidations du module).
 */
export const changeCountryAsync = createAppAsyncThunk<
  void,
  ChangeCountryCommand
>("auth/changeCountry", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.auth.authWriteGateway.changeCountry(command),
    rejectWithValue,
  }),
);
