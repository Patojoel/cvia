import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { EditCoverLetterCommand } from "./EditCoverLetterCommand";
import type { EditCoverLetterResponse } from "./EditCoverLetterResponse";

/** UC-062 R7 : enregistre la lettre retouchée, gratuit ; une version est créée. */
export const editCoverLetterAsync = createAppAsyncThunk<
  EditCoverLetterResponse,
  EditCoverLetterCommand
>("cvs/editCoverLetter", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.editCoverLetter(command),
    rejectWithValue,
  }),
);
