import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SendApplicationResponse } from "../send-application/SendApplicationResponse";
import type { SendFollowUpCommand } from "./SendFollowUpCommand";

/** UC-092 : envoyer la relance, ou noter celle déjà envoyée. */
export const sendFollowUpAsync = createAppAsyncThunk<
  SendApplicationResponse,
  SendFollowUpCommand
>("applications/sendFollowUp", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.applications.applicationsWriteGateway.sendFollowUp(
        command,
      ),
    rejectWithValue,
  }),
);
