import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

/** UC-040 : retire la photo et sa retouche. */
export const deleteCvPhotoAsync = createAppAsyncThunk<void, void>(
  "documents/deleteCvPhoto",
  (_command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.candidate.documents.documentsWriteGateway.deleteCvPhoto(),
      rejectWithValue,
    }),
);
