import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { CreateGlobalCvCommand } from "./CreateGlobalCvCommand";

/** UC-038 : crée le CV global ; le même envoi répété rend le même CV (R6). */
export const createGlobalCvAsync = createAppAsyncThunk<
  void,
  CreateGlobalCvCommand
>("cvs/createGlobalCv", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.cvs.cvsWriteGateway.createGlobalCv(command),
    rejectWithValue,
  }),
);
