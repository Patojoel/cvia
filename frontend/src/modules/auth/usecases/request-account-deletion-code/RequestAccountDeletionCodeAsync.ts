import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestOtpResponse } from "../request-otp/RequestOtpResponse";
import type { RequestAccountDeletionCodeCommand } from "./RequestAccountDeletionCodeCommand";

/** UC-010 : envoie au numéro du compte le code qui confirmera la suppression. */
export const requestAccountDeletionCodeAsync = createAppAsyncThunk<
  RequestOtpResponse,
  RequestAccountDeletionCodeCommand
>("auth/requestAccountDeletionCode", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.auth.authWriteGateway.requestAccountDeletionCode(command),
    rejectWithValue,
  }),
);
