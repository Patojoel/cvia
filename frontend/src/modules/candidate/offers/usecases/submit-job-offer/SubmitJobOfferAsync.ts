import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { SubmitJobOfferCommand } from "./SubmitJobOfferCommand";
import type { SubmitJobOfferResponse } from "./SubmitJobOfferResponse";

/** UC-050 à UC-052 : donner une offre, lue gratuitement en tâche de fond. */
export const submitJobOfferAsync = createAppAsyncThunk<
  SubmitJobOfferResponse,
  SubmitJobOfferCommand
>("offers/submitJobOffer", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.offers.offersWriteGateway.submitJobOffer(command),
    rejectWithValue,
  }),
);
