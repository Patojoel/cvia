import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SetUsdRateCommand } from "./SetUsdRateCommand";

/** UC-081 : taux qui sert au ratio du coût IA. */
export const setUsdRateAsync = createAppAsyncThunk<void, SetUsdRateCommand>(
  "admin/setUsdRate",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.admin.billing.billingWriteGateway.setUsdRate(command),
      rejectWithValue,
    }),
);
