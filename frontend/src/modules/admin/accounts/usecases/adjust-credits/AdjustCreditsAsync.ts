import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { AdjustCreditsCommand } from "./AdjustCreditsCommand";
import type { AdjustCreditsResponse } from "./AdjustCreditsResponse";

/** UC-076 : ajoute une ligne au grand livre, avec son motif. */
export const adjustCreditsAsync = createAppAsyncThunk<
  AdjustCreditsResponse,
  AdjustCreditsCommand
>("admin/adjustCredits", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.accounts.accountsWriteGateway.adjustCredits(command),
    rejectWithValue,
  }),
);
