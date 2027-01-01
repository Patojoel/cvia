import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { StopSourceCommand } from "./StopSourceCommand";

/** UC-119 R11 : le site n'est plus lu ; la raison est facultative. */
export const stopSourceAsync = createAppAsyncThunk<void, StopSourceCommand>(
  "admin/stopSource",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.admin.catalog.catalogWriteGateway.stop(command),
      rejectWithValue,
    }),
);
