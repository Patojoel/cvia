import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RestoreCoverLetterVersionCommand } from "./RestoreCoverLetterVersionCommand";

/** UC-062 R8 : revenir à une version de la lettre, gratuit ; le retour crée une version. */
export const restoreCoverLetterVersionAsync = createAppAsyncThunk<
  void,
  RestoreCoverLetterVersionCommand
>("cvs/restoreCoverLetterVersion", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.restoreCoverLetterVersion(
        command,
      ),
    rejectWithValue,
  }),
);
