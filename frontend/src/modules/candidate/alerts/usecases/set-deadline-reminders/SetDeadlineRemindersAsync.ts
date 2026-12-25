import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import { alertsApi } from "../../infra/api/alertsApi";
import type { SetDeadlineRemindersCommand } from "./SetDeadlineRemindersCommand";
import type { SetDeadlineRemindersResponse } from "./SetDeadlineRemindersResponse";

/** L'interrupteur change tout de suite ; un refus le remet comme avant. */
export const setDeadlineRemindersAsync = createAppAsyncThunk<
  SetDeadlineRemindersResponse,
  SetDeadlineRemindersCommand
>(
  "alerts/setDeadlineReminders",
  async ({ remindsDeadlines }, { dispatch, extra, rejectWithValue }) => {
    const patch = dispatch(
      alertsApi.util.updateQueryData(
        "getMyNotifications",
        undefined,
        (settings) => {
          settings.remindsDeadlines = remindsDeadlines;
        },
      ),
    );
    return apiMiddleware({
      apiCall:
        extra.candidate.alerts.alertsWriteGateway.setDeadlineReminders(
          remindsDeadlines,
        ),
      rejectWithValue: (error) => {
        patch.undo();
        return rejectWithValue(error);
      },
    });
  },
);
