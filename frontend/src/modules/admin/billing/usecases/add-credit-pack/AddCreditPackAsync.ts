import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { AddCreditPackCommand } from "./AddCreditPackCommand";

/** UC-077 : crée un pack, hors vente. */
export const addPackAsync = createAppAsyncThunk<void, AddCreditPackCommand>(
  "admin/addPack",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.admin.billing.billingWriteGateway.addPack(command),
      rejectWithValue,
    }),
);
