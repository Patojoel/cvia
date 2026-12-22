import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { TranscribeAudioCommand } from "./TranscribeAudioCommand";

/** UC-033 : rend le texte, que le candidat relit et corrige avant de valider. */
export const transcribeAudioAsync = createAppAsyncThunk<
  string,
  TranscribeAudioCommand
>("cvs/transcribeAudio", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.cvs.cvsWriteGateway.transcribeAudio(command),
    rejectWithValue,
  }),
);
