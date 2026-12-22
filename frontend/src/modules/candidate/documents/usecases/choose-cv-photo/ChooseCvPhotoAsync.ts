import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ChooseCvPhotoCommand } from "./ChooseCvPhotoCommand";

/** UC-046 R7 : la photo montrée sur le CV, gratuit. */
export const chooseCvPhotoAsync = createAppAsyncThunk<
  void,
  ChooseCvPhotoCommand
>("documents/chooseCvPhoto", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.documents.documentsWriteGateway.chooseCvPhoto(command),
    rejectWithValue,
  }),
);
