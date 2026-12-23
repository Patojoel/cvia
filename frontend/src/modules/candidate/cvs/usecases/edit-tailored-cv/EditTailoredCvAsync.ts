import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { EditTailoredCvCommand } from "./EditTailoredCvCommand";
import type { EditTailoredCvResponse } from "./EditTailoredCvResponse";

/** UC-064 : enregistre le CV adapté modifié, gratuit ; une version est créée (UC-065). */
export const editTailoredCvAsync = createAppAsyncThunk<
  EditTailoredCvResponse,
  EditTailoredCvCommand
>("cvs/editTailoredCv", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.editTailoredCv(command),
    rejectWithValue,
  }),
);
