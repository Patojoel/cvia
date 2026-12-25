import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestProjectDescriptionCommand } from "./RequestProjectDescriptionCommand";
import type { RequestProjectDescriptionResponse } from "./RequestProjectDescriptionResponse";

export const requestProjectDescriptionAsync = createAppAsyncThunk<
  RequestProjectDescriptionResponse,
  RequestProjectDescriptionCommand
>("portfolio/requestDescription", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.portfolio.portfolioWriteGateway.requestDescription(
        command,
      ),
    rejectWithValue,
  }),
);
