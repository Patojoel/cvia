import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DeleteTailoredCvCommand } from "./DeleteTailoredCvCommand";

/** UC-061 R2 : supprimer un CV adapté. */
export const deleteTailoredCvAsync = createAppAsyncThunk<
  void,
  DeleteTailoredCvCommand
>("cvs/deleteTailoredCv", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.deleteTailoredCv(command),
    rejectWithValue,
  }),
);
