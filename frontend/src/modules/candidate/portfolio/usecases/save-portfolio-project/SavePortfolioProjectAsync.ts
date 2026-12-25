import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SavePortfolioProjectCommand } from "./SavePortfolioProjectCommand";

export const savePortfolioProjectAsync = createAppAsyncThunk<
  void,
  SavePortfolioProjectCommand
>("portfolio/saveProject", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.portfolio.portfolioWriteGateway.saveProject(command),
    rejectWithValue,
  }),
);
