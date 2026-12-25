import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SavePublicLinkCommand } from "./SavePublicLinkCommand";
import type { SavePublicLinkResponse } from "./SavePublicLinkResponse";

export const savePublicLinkAsync = createAppAsyncThunk<
  SavePublicLinkResponse,
  SavePublicLinkCommand
>("sharing/savePublicLink", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.sharing.sharingWriteGateway.savePublicLink(command),
    rejectWithValue,
  }),
);
