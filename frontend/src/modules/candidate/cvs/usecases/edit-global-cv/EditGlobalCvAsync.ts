import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { EditGlobalCvCommand } from "./EditGlobalCvCommand";
import type { EditGlobalCvResponse } from "./EditGlobalCvResponse";

/** UC-036 : enregistrement automatique, gratuit ; le score se relit ensuite. */
export const editGlobalCvAsync = createAppAsyncThunk<
  EditGlobalCvResponse,
  EditGlobalCvCommand
>("cvs/editGlobalCv", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.cvs.cvsWriteGateway.editGlobalCv(command),
    rejectWithValue,
  }),
);
