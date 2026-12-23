import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestCoverLetterCommand } from "./RequestCoverLetterCommand";
import type { RequestCoverLetterResponse } from "./RequestCoverLetterResponse";

/** UC-062 : réserve 2 crédits et lance l'écriture (ou la réécriture dans un autre ton) de la lettre. */
export const requestCoverLetterAsync = createAppAsyncThunk<
  RequestCoverLetterResponse,
  RequestCoverLetterCommand
>("cvs/requestCoverLetter", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.requestCoverLetter(command),
    rejectWithValue,
  }),
);
