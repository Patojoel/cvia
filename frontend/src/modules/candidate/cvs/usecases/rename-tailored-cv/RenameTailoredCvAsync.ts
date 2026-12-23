import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RenameTailoredCvCommand } from "./RenameTailoredCvCommand";
import type { RenameTailoredCvResponse } from "./RenameTailoredCvResponse";

/** UC-061 R2 : renommer un CV adapté, gratuitement. */
export const renameTailoredCvAsync = createAppAsyncThunk<
  RenameTailoredCvResponse,
  RenameTailoredCvCommand
>("cvs/renameTailoredCv", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.renameTailoredCv(command),
    rejectWithValue,
  }),
);
