import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestTailoredCvCommand } from "./RequestTailoredCvCommand";
import type { RequestTailoredCvResponse } from "./RequestTailoredCvResponse";

/** UC-060 : réserve les 3 crédits et lance la génération du CV adapté. */
export const requestTailoredCvAsync = createAppAsyncThunk<
  RequestTailoredCvResponse,
  RequestTailoredCvCommand
>("cvs/requestTailoredCv", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.requestTailoredCv(command),
    rejectWithValue,
  }),
);
