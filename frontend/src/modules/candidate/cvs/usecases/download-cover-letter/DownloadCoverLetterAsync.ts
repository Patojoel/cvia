import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DownloadCoverLetterCommand } from "./DownloadCoverLetterCommand";

/** UC-062 R6 : le fichier de la lettre ; l'adresse rendue (`blob:`) est à libérer après usage. */
export const downloadCoverLetterAsync = createAppAsyncThunk<
  string,
  DownloadCoverLetterCommand
>("cvs/downloadCoverLetter", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.downloadCoverLetter(command),
    rejectWithValue,
  }),
);
