import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RestoreTailoredCvVersionCommand } from "./RestoreTailoredCvVersionCommand";

/** UC-065 : revenir à une version, gratuit ; le retour crée une nouvelle version. */
export const restoreTailoredCvVersionAsync = createAppAsyncThunk<
  void,
  RestoreTailoredCvVersionCommand
>("cvs/restoreTailoredCvVersion", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.restoreTailoredCvVersion(
        command,
      ),
    rejectWithValue,
  }),
);
