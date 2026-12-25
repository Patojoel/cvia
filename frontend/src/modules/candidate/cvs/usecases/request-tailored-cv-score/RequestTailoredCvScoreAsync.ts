import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestTailoredCvScoreCommand } from "./RequestTailoredCvScoreCommand";
import type { RequestTailoredCvScoreResponse } from "./RequestTailoredCvScoreResponse";

export const requestTailoredCvScoreAsync = createAppAsyncThunk<
  RequestTailoredCvScoreResponse,
  RequestTailoredCvScoreCommand
>("cvs/requestTailoredCvScore", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.requestTailoredCvScore(
        command,
      ),
    rejectWithValue,
  }),
);
