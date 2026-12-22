import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ConfirmCvImportCommand } from "./ConfirmCvImportCommand";

export const confirmCvImportAsync = createAppAsyncThunk<
  void,
  ConfirmCvImportCommand
>("cvs/confirmCvImport", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.cvs.cvsWriteGateway.confirmCvImport(command),
    rejectWithValue,
  }),
);
