import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ReviseCreditPackCommand } from "./ReviseCreditPackCommand";

/** UC-078 : noms, crédits, prix et ordre d'un pack. */
export const revisePackAsync = createAppAsyncThunk<
  void,
  ReviseCreditPackCommand
>("admin/revisePack", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.billing.billingWriteGateway.revisePack(command),
    rejectWithValue,
  }),
);
