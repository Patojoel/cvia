import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ReviewSourceTermsCommand } from "./ReviewSourceTermsCommand";

/** UC-119 R6 à R9 : ce que disent les conditions, lues par une personne. */
export const reviewSourceTermsAsync = createAppAsyncThunk<
  void,
  ReviewSourceTermsCommand
>("admin/reviewSourceTerms", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.catalog.catalogWriteGateway.reviewTerms(command),
    rejectWithValue,
  }),
);
