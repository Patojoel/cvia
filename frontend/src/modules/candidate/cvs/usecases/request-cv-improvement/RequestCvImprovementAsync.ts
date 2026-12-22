import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestCvImprovementCommand } from "./RequestCvImprovementCommand";
import type { RequestCvImprovementResponse } from "./RequestCvImprovementResponse";

/** UC-047 : réserve les crédits et lance l'amélioration ; débit quand les propositions sont prêtes. */
export const requestCvImprovementAsync = createAppAsyncThunk<
  RequestCvImprovementResponse,
  RequestCvImprovementCommand
>("cvs/requestCvImprovement", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.candidate.cvs.cvsWriteGateway.requestCvImprovement(command),
    rejectWithValue,
  }),
);
