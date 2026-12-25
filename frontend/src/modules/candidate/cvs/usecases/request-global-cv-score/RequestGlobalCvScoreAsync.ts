import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestGlobalCvScoreResponse } from "./RequestGlobalCvScoreResponse";

/** UC-095 : noter le CV global (gratuit, 20 par jour). Aucun paramètre : c'est le mien. */
export const requestGlobalCvScoreAsync =
  createAppAsyncThunk<RequestGlobalCvScoreResponse>(
    "cvs/requestGlobalCvScore",
    (_, { extra, rejectWithValue }) =>
      apiMiddleware({
        apiCall: extra.candidate.cvs.cvsWriteGateway.requestGlobalCvScore(),
        rejectWithValue,
      }),
  );
