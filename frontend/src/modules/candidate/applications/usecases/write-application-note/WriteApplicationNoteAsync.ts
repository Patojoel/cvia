import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { WriteApplicationNoteCommand } from "./WriteApplicationNoteCommand";

/** UC-091 : écrire la note. */
export const writeApplicationNoteAsync = createAppAsyncThunk<
  void,
  WriteApplicationNoteCommand
>("applications/writeApplicationNote", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.applications.applicationsWriteGateway.writeNote(command),
    rejectWithValue,
  }),
);
