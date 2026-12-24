import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SendApplicationCommand } from "./SendApplicationCommand";
import type { SendApplicationResponse } from "./SendApplicationResponse";

/** UC-090 : envoyer la candidature, ou noter celle déjà envoyée. */
export const sendApplicationAsync = createAppAsyncThunk<
  SendApplicationResponse,
  SendApplicationCommand
>("applications/sendApplication", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.applications.applicationsWriteGateway.sendApplication(
        command,
      ),
    rejectWithValue,
  }),
);
