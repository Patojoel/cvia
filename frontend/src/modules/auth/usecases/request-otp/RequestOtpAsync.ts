import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestOtpCommand } from "./RequestOtpCommand";
import type { RequestOtpResponse } from "./RequestOtpResponse";

/** UC-002 : envoie un code OTP au numéro sur le canal ouvert dans le pays. */
export const requestOtpAsync = createAppAsyncThunk<
  RequestOtpResponse,
  RequestOtpCommand
>("auth/requestOtp", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.auth.authWriteGateway.requestOtp(command),
    rejectWithValue,
  }),
);
