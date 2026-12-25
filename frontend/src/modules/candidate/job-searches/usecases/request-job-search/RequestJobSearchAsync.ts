import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestJobSearchCommand } from "./RequestJobSearchCommand";
import type { RequestJobSearchResponse } from "./RequestJobSearchResponse";

/** UC-096 : les crédits sont réservés au lancement, rendus si rien n'est trouvé. */
export const requestJobSearchAsync = createAppAsyncThunk<
  RequestJobSearchResponse,
  RequestJobSearchCommand
>("jobSearches/requestJobSearch", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.jobSearches.jobSearchesWriteGateway.requestJobSearch(
        command,
      ),
    rejectWithValue,
  }),
);
