import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SaveJobAlertCommand } from "./SaveJobAlertCommand";
import type { SaveJobAlertResponse } from "./SaveJobAlertResponse";

export const saveJobAlertAsync = createAppAsyncThunk<
  SaveJobAlertResponse,
  SaveJobAlertCommand
>("alerts/saveJobAlert", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.alerts.alertsWriteGateway.saveJobAlert(command),
    rejectWithValue,
  }),
);
