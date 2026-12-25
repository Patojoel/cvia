import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DeleteJobAlertCommand } from "./DeleteJobAlertCommand";
import type { DeleteJobAlertResponse } from "./DeleteJobAlertResponse";

export const deleteJobAlertAsync = createAppAsyncThunk<
  DeleteJobAlertResponse,
  DeleteJobAlertCommand
>("alerts/deleteJobAlert", ({ alertId }, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.alerts.alertsWriteGateway.deleteJobAlert(alertId),
    rejectWithValue,
  }),
);
