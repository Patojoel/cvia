import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestCvTranslationCommand } from "./RequestCvTranslationCommand";
import type { RequestCvTranslationResponse } from "./RequestCvTranslationResponse";

/** UC-097 : réserve les 2 crédits et lance la traduction. */
export const requestCvTranslationAsync = createAppAsyncThunk<
  RequestCvTranslationResponse,
  RequestCvTranslationCommand
>("cvs/requestCvTranslation", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.requestCvTranslation(command),
    rejectWithValue,
  }),
);
