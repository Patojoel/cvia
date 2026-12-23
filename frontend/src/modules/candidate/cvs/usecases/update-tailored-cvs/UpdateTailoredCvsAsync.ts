import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { UpdateTailoredCvsCommand } from "./UpdateTailoredCvsCommand";
import type { UpdateTailoredCvsResponse } from "./UpdateTailoredCvsResponse";

/** UC-067 : recopie les ajouts et changements du CV global dans les CV choisis, gratuit, sans IA. */
export const updateTailoredCvsAsync = createAppAsyncThunk<
  UpdateTailoredCvsResponse,
  UpdateTailoredCvsCommand
>("cvs/updateTailoredCvs", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.updateTailoredCvs(command),
    rejectWithValue,
  }),
);
