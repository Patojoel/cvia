import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

/**
 * UC-037 : supprime le CV global, sa photo, son brouillon et sa mise en page.
 * Gratuit ; les crédits dépensés ne sont pas rendus.
 */
export const deleteGlobalCvAsync = createAppAsyncThunk<void, void>(
  "cvs/deleteGlobalCv",
  (_command, { extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.candidate.cvs.cvsWriteGateway.deleteGlobalCv(),
      rejectWithValue,
    }),
);
