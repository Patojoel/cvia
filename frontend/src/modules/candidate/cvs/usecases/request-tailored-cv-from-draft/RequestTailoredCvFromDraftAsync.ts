import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestTailoredCvResponse } from "../request-tailored-cv/RequestTailoredCvResponse";
import type { RequestTailoredCvFromDraftCommand } from "./RequestTailoredCvFromDraftCommand";

/** UC-063 : réserve 4 crédits, crée le CV global depuis le brouillon, puis le CV adapté. */
export const requestTailoredCvFromDraftAsync = createAppAsyncThunk<
  RequestTailoredCvResponse,
  RequestTailoredCvFromDraftCommand
>("cvs/requestTailoredCvFromDraft", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.requestTailoredCvFromDraft(
        command,
      ),
    rejectWithValue,
  }),
);
