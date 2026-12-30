import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

/** UC-110 R4 : retirer le site du web ; l'adresse reste réservée au compte. */
export const unpublishSiteAsync = createAppAsyncThunk<void, void>(
  "portfolio/unpublishSite",
  (_command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.candidate.portfolio.portfolioWriteGateway.unpublishSite(),
      rejectWithValue,
    }),
);
