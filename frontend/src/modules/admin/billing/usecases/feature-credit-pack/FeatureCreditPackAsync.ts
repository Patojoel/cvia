import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { FeatureCreditPackCommand } from "./FeatureCreditPackCommand";

/** UC-078 R3 : un seul pack mis en avant par pays. */
export const featurePackAsync = createAppAsyncThunk<
  void,
  FeatureCreditPackCommand
>("admin/featurePack", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.billing.billingWriteGateway.featurePack(command),
    rejectWithValue,
  }),
);
