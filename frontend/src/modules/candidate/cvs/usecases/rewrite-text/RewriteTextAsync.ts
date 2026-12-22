import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RewriteTextCommand } from "./RewriteTextCommand";

/** UC-032 : rend la proposition en lignes ; rien n'est changé sans l'accord du candidat (R6). */
export const rewriteTextAsync = createAppAsyncThunk<
  string[],
  RewriteTextCommand
>("cvs/rewriteText", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.cvs.cvsWriteGateway.rewriteText(command),
    rejectWithValue,
  }),
);
