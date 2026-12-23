import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DuplicateTailoredCvCommand } from "./DuplicateTailoredCvCommand";

/** UC-061 R2 : dupliquer un CV adapté prêt, gratuitement. */
export const duplicateTailoredCvAsync = createAppAsyncThunk<
  void,
  DuplicateTailoredCvCommand
>("cvs/duplicateTailoredCv", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.duplicateTailoredCv(command),
    rejectWithValue,
  }),
);
