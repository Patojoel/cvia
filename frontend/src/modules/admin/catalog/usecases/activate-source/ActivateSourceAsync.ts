import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ActivateSourceCommand } from "./ActivateSourceCommand";

/** UC-119 R11 : le site sera lu chaque nuit. */
export const activateSourceAsync = createAppAsyncThunk<
  void,
  ActivateSourceCommand
>("admin/activateSource", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.catalog.catalogWriteGateway.activate(command),
    rejectWithValue,
  }),
);
