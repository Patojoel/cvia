import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { OpenAlertOfferCommand } from "./OpenAlertOfferCommand";
import type { OpenAlertOfferResponse } from "./OpenAlertOfferResponse";

export const openAlertOfferAsync = createAppAsyncThunk<
  OpenAlertOfferResponse,
  OpenAlertOfferCommand
>("alerts/openAlertOffer", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.alerts.alertsWriteGateway.openAlertOffer(command),
    rejectWithValue,
  }),
);
