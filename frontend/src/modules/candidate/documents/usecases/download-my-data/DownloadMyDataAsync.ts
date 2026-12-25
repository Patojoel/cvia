import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DownloadMyDataResponse } from "./DownloadMyDataResponse";

/** UC-107 : l'archive des données du compte, gratuite ; l'adresse rendue est à libérer après usage. */
export const downloadMyDataAsync = createAppAsyncThunk<
  DownloadMyDataResponse,
  void
>("documents/downloadMyData", (_, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.documents.documentsWriteGateway.downloadMyData(),
    rejectWithValue,
  }),
);
