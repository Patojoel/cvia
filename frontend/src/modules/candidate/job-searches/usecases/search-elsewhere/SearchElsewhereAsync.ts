import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SearchElsewhereCommand } from "./SearchElsewhereCommand";

/** UC-121 R8 : le prix maximum est réservé ; ce qui n'est pas trouvé est rendu. */
export const searchElsewhereAsync = createAppAsyncThunk<
  void,
  SearchElsewhereCommand
>("jobSearches/searchElsewhere", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.jobSearches.jobSearchesWriteGateway.searchElsewhere(
        command,
      ),
    rejectWithValue,
  }),
);
