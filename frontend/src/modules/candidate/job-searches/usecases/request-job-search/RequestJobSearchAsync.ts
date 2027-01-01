import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestJobSearchCommand } from "./RequestJobSearchCommand";
import type { RequestJobSearchResponse } from "./RequestJobSearchResponse";

/** UC-121 R5 : les offres de notre base sont données et débitées aussitôt ; ailleurs, les crédits sont réservés, puis rendus si rien n'est trouvé. */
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
