import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DownloadCvDocumentCommand } from "./DownloadCvDocumentCommand";
import type { DownloadCvDocumentResponse } from "./DownloadCvDocumentResponse";

/** UC-042, UC-043 : le fichier du CV, gratuit ; l'adresse rendue est à libérer après usage. */
export const downloadCvDocumentAsync = createAppAsyncThunk<
  DownloadCvDocumentResponse,
  DownloadCvDocumentCommand
>("documents/downloadCvDocument", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.documents.documentsWriteGateway.downloadCvDocument(
        command,
      ),
    rejectWithValue,
  }),
);
