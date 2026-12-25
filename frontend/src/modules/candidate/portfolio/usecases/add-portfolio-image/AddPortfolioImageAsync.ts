import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { AddPortfolioImageCommand } from "./AddPortfolioImageCommand";

export const addPortfolioImageAsync = createAppAsyncThunk<
  void,
  AddPortfolioImageCommand
>("portfolio/addImage", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.portfolio.portfolioWriteGateway.addImage(command),
    rejectWithValue,
  }),
);
