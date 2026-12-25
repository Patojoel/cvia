import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SetWelcomeBonusCommand } from "./SetWelcomeBonusCommand";

/** UC-081 : crédits offerts aux prochains numéros vérifiés. */
export const setWelcomeBonusAsync = createAppAsyncThunk<
  void,
  SetWelcomeBonusCommand
>("admin/setWelcomeBonus", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.billing.billingWriteGateway.setWelcomeBonus(command),
    rejectWithValue,
  }),
);
