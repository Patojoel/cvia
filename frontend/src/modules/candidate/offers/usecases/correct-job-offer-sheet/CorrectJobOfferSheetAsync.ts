import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { CorrectJobOfferSheetCommand } from "./CorrectJobOfferSheetCommand";
import type { CorrectJobOfferSheetResponse } from "./CorrectJobOfferSheetResponse";

/** UC-053 : corriger la fiche, gratuitement ; la correction ne vaut que pour ce candidat. */
export const correctJobOfferSheetAsync = createAppAsyncThunk<
  CorrectJobOfferSheetResponse,
  CorrectJobOfferSheetCommand
>("offers/correctJobOfferSheet", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.offers.offersWriteGateway.correctJobOfferSheet(command),
    rejectWithValue,
  }),
);
