import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SetPaymentMethodOpenCommand } from "./SetPaymentMethodOpenCommand";

/** UC-080 : ouvre ou ferme un moyen de paiement. */
export const setPaymentMethodOpenAsync = createAppAsyncThunk<
  void,
  SetPaymentMethodOpenCommand
>("admin/setPaymentMethodOpen", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.admin.billing.billingWriteGateway.setPaymentMethodOpen(command),
    rejectWithValue,
  }),
);
