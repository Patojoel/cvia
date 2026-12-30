import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { PublishSiteCommand } from "./PublishSiteCommand";

export const publishSiteAsync = createAppAsyncThunk<void, PublishSiteCommand>(
  "portfolio/publishSite",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall:
        extra.candidate.portfolio.portfolioWriteGateway.publishSite(command),
      rejectWithValue,
    }),
);
