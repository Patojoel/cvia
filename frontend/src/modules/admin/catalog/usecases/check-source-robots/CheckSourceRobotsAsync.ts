import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { CheckSourceRobotsCommand } from "./CheckSourceRobotsCommand";
import type { CheckSourceRobotsResponse } from "./CheckSourceRobotsResponse";

/** UC-119 R6 : le service lit robots.txt lui-même, personne ne le saisit. */
export const checkSourceRobotsAsync = createAppAsyncThunk<
  CheckSourceRobotsResponse,
  CheckSourceRobotsCommand
>("admin/checkSourceRobots", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.catalog.catalogWriteGateway.checkRobots(command),
    rejectWithValue,
  }),
);
