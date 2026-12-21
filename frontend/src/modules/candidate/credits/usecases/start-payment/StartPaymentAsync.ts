import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { StartPaymentCommand } from "./StartPaymentCommand";
import type { StartPaymentResponse } from "./StartPaymentResponse";

/**
 * UC-023 : lance l'encaissement chez l'opérateur. Les crédits n'arrivent qu'à
 * la confirmation : l'écran d'attente suit ensuite le paiement.
 */
export const startPaymentAsync = createAppAsyncThunk<
  StartPaymentResponse,
  StartPaymentCommand
>("credits/startPayment", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.credits.creditsWriteGateway.startPayment(command),
    rejectWithValue,
  }),
);
