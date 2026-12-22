import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { UploadCvPhotoCommand } from "./UploadCvPhotoCommand";

/** UC-040 : envoie ou remplace la photo ; une retouche existante est retirée. */
export const uploadCvPhotoAsync = createAppAsyncThunk<
  void,
  UploadCvPhotoCommand
>("documents/uploadCvPhoto", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.documents.documentsWriteGateway.uploadCvPhoto(command),
    rejectWithValue,
  }),
);
