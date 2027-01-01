import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ObtainAlertOffersCommand } from "./ObtainAlertOffersCommand";
import type { ObtainAlertOffersResponse } from "./ObtainAlertOffersResponse";

/** UC-121 A3 : les offres sont données et débitées aussitôt. */
export const obtainAlertOffersAsync = createAppAsyncThunk<
  ObtainAlertOffersResponse,
  ObtainAlertOffersCommand
>("alerts/obtainAlertOffers", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.alerts.alertsWriteGateway.obtainAlertOffers(command),
    rejectWithValue,
  }),
);
