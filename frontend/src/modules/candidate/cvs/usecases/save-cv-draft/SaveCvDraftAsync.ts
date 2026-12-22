import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SaveCvDraftCommand } from "./SaveCvDraftCommand";

export const saveCvDraftAsync = createAppAsyncThunk<void, SaveCvDraftCommand>(
  "cvs/saveCvDraft",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.candidate.cvs.cvsWriteGateway.saveCvDraft(command),
      rejectWithValue,
    }),
);
