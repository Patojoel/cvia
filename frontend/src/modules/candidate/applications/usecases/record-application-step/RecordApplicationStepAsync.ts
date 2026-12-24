import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RecordApplicationStepCommand } from "./RecordApplicationStepCommand";

/** UC-091 : noter l'étape. */
export const recordApplicationStepAsync = createAppAsyncThunk<
  void,
  RecordApplicationStepCommand
>("applications/recordApplicationStep", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.applications.applicationsWriteGateway.recordStep(command),
    rejectWithValue,
  }),
);
