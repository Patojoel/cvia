import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ClosePublicLinkCommand } from "./ClosePublicLinkCommand";

export const closePublicLinkAsync = createAppAsyncThunk<
  void,
  ClosePublicLinkCommand
>("sharing/closePublicLink", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.sharing.sharingWriteGateway.closePublicLink(command),
    rejectWithValue,
  }),
);
