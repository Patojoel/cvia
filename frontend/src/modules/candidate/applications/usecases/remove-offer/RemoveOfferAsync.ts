import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import { applicationsApi } from "../../infra/api/applicationsApi";
import type { RemoveOfferCommand } from "./RemoveOfferCommand";
import type { RemoveOfferResponse } from "./RemoveOfferResponse";

/** La ligne part tout de suite ; un refus la remet. */
export const removeOfferAsync = createAppAsyncThunk<
  RemoveOfferResponse,
  RemoveOfferCommand
>(
  "applications/removeOffer",
  (command, { dispatch, extra, rejectWithValue }) => {
    const patch = dispatch(
      applicationsApi.util.updateQueryData(
        "listMyOffers",
        undefined,
        (offers) => offers.filter((offer) => offer.id !== command.offerId),
      ),
    );
    return apiMiddleware({
      apiCall:
        extra.candidate.applications.applicationsWriteGateway.removeOffer(
          command,
        ),
      rejectWithValue: (error) => {
        patch.undo();
        return rejectWithValue(error);
      },
    });
  },
);
