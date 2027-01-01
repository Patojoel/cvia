import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RemovePostingCommand } from "./RemovePostingCommand";

/** UC-119 R14 : l'annonce quitte la base et n'y revient pas la nuit suivante. */
export const removePostingAsync = createAppAsyncThunk<
  void,
  RemovePostingCommand
>("admin/removePosting", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.catalog.catalogWriteGateway.removePosting(command),
    rejectWithValue,
  }),
);
