import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SavePortfolioCommand } from "./SavePortfolioCommand";

export const savePortfolioAsync = createAppAsyncThunk<
  void,
  SavePortfolioCommand
>("portfolio/save", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.portfolio.portfolioWriteGateway.savePortfolio(command),
    rejectWithValue,
  }),
);
