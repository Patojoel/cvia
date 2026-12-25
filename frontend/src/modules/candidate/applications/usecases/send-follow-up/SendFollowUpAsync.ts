import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SendApplicationResponse } from "../send-application/SendApplicationResponse";
import type { SendFollowUpCommand } from "./SendFollowUpCommand";

/** UC-092 : noter la relance que le candidat vient d'envoyer. */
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
