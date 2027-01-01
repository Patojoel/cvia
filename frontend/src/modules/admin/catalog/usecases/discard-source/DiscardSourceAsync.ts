import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DiscardSourceCommand } from "./DiscardSourceCommand";

/** UC-119 R7 : le site ne sera pas lu, avec une raison écrite. */
export const discardSourceAsync = createAppAsyncThunk<
  void,
  DiscardSourceCommand
>("admin/discardSource", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.catalog.catalogWriteGateway.discard(command),
    rejectWithValue,
  }),
);
