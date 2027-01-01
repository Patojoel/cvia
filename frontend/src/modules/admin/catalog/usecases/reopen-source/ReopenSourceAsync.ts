import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ReopenSourceCommand } from "./ReopenSourceCommand";

/** UC-119 R7 : seul un accord écrit du site remet une source à contrôler. */
export const reopenSourceAsync = createAppAsyncThunk<void, ReopenSourceCommand>(
  "admin/reopenSource",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.admin.catalog.catalogWriteGateway.reopen(command),
      rejectWithValue,
    }),
);
