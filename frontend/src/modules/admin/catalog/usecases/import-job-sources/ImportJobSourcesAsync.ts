import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ImportJobSourcesCommand } from "./ImportJobSourcesCommand";
import type { ImportJobSourcesResponse } from "./ImportJobSourcesResponse";

/** UC-119 R1 à R5 : ajoute les sites d'une liste, tous à contrôler. */
export const importJobSourcesAsync = createAppAsyncThunk<
  ImportJobSourcesResponse,
  ImportJobSourcesCommand
>("admin/importJobSources", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.catalog.catalogWriteGateway.importSources(command),
    rejectWithValue,
  }),
);
