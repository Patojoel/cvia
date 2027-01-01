import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ChangeSourceAccessCommand } from "./ChangeSourceAccessCommand";

/** UC-119 R6 : l'adresse de la liste d'offres et la façon de la lire. */
export const changeSourceAccessAsync = createAppAsyncThunk<
  void,
  ChangeSourceAccessCommand
>("admin/changeSourceAccess", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.catalog.catalogWriteGateway.changeAccess(command),
    rejectWithValue,
  }),
);
