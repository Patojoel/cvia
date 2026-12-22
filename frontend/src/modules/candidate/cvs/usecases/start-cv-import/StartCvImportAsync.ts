import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { AiJobStartedResponse } from "../complete-cv-draft/AiJobStartedResponse";
import type { StartCvImportCommand } from "./StartCvImportCommand";

/** UC-034 : réserve les 3 crédits et lance la lecture du fichier. */
export const startCvImportAsync = createAppAsyncThunk<
  AiJobStartedResponse,
  StartCvImportCommand
>("cvs/startCvImport", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.cvs.cvsWriteGateway.startCvImport(command),
    rejectWithValue,
  }),
);
