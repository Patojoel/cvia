import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { AiJobStartedResponse } from "./AiJobStartedResponse";
import type { CompleteCvDraftCommand } from "./CompleteCvDraftCommand";

/** UC-031 R4 : réserve les 3 crédits et lance la création ; débit à la réussite. */
export const completeCvDraftAsync = createAppAsyncThunk<
  AiJobStartedResponse,
  CompleteCvDraftCommand
>("cvs/completeCvDraft", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.cvs.cvsWriteGateway.completeCvDraft(command),
    rejectWithValue,
  }),
);
