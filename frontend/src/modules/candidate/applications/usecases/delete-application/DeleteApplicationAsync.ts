import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DeleteApplicationCommand } from "./DeleteApplicationCommand";

/** UC-091 : supprimer la candidature du suivi. */
export const deleteApplicationAsync = createAppAsyncThunk<
  void,
  DeleteApplicationCommand
>("applications/deleteApplication", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.applications.applicationsWriteGateway.deleteApplication(
        command,
      ),
    rejectWithValue,
  }),
);
