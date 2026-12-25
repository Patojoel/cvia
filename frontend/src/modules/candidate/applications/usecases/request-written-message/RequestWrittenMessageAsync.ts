import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestWrittenMessageCommand } from "./RequestWrittenMessageCommand";
import type { RequestWrittenMessageResponse } from "./RequestWrittenMessageResponse";

/** UC-098 : réserve 1 crédit et lance l'écriture. */
export const requestWrittenMessageAsync = createAppAsyncThunk<
  RequestWrittenMessageResponse,
  RequestWrittenMessageCommand
>("applications/requestWrittenMessage", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.applications.applicationsWriteGateway.requestWrittenMessage(
        command,
      ),
    rejectWithValue,
  }),
);
