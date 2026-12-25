import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SetDefaultLanguageCommand } from "./SetDefaultLanguageCommand";

/** UC-081 : langue proposée au premier lancement. */
export const setDefaultLanguageAsync = createAppAsyncThunk<
  void,
  SetDefaultLanguageCommand
>("admin/setDefaultLanguage", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.admin.billing.billingWriteGateway.setDefaultLanguage(command),
    rejectWithValue,
  }),
);
