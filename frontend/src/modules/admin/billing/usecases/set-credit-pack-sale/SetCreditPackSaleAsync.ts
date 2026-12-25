import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SetCreditPackSaleCommand } from "./SetCreditPackSaleCommand";

/** UC-079 : met un pack en vente, ou le retire. */
export const setPackSaleAsync = createAppAsyncThunk<
  void,
  SetCreditPackSaleCommand
>("admin/setPackSale", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.billing.billingWriteGateway.setPackSale(command),
    rejectWithValue,
  }),
);
