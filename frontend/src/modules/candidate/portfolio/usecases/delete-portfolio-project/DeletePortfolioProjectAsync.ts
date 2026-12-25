import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { DeletePortfolioProjectCommand } from "./DeletePortfolioProjectCommand";

export const deletePortfolioProjectAsync = createAppAsyncThunk<
  void,
  DeletePortfolioProjectCommand
>("portfolio/deleteProject", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.portfolio.portfolioWriteGateway.deleteProject(command),
    rejectWithValue,
  }),
);
