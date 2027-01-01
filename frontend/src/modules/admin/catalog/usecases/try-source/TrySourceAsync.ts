import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { TrySourceCommand } from "./TrySourceCommand";

/** UC-119 R10 : lire la liste et 5 annonces au plus, sans rien donner aux candidats. */
export const trySourceAsync = createAppAsyncThunk<void, TrySourceCommand>(
  "admin/trySource",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.admin.catalog.catalogWriteGateway.trySource(command),
      rejectWithValue,
    }),
);
