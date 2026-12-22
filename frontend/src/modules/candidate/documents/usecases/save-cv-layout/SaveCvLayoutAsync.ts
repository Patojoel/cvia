import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SaveCvLayoutCommand } from "./SaveCvLayoutCommand";

/** UC-041, UC-045 : mémorise le modèle, le format et la photo, gratuit. */
export const saveCvLayoutAsync = createAppAsyncThunk<void, SaveCvLayoutCommand>(
  "documents/saveCvLayout",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall:
        extra.candidate.documents.documentsWriteGateway.saveCvLayout(command),
      rejectWithValue,
    }),
);
