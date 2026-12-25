import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DeletePortfolioImageCommand } from "./DeletePortfolioImageCommand";

export const deletePortfolioImageAsync = createAppAsyncThunk<
  void,
  DeletePortfolioImageCommand
>("portfolio/deleteImage", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.portfolio.portfolioWriteGateway.deleteImage(command),
    rejectWithValue,
  }),
);
