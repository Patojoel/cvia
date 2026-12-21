import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestOtpCommand } from "./RequestOtpCommand";
import type { RequestOtpResponse } from "./RequestOtpResponse";

/** UC-002 : envoie un code OTP au numéro (par SMS, ou WhatsApp si le pays l'ouvre). */
export const requestOtpAsync = createAppAsyncThunk<
  RequestOtpResponse,
  RequestOtpCommand
>("auth/requestOtp", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.auth.authWriteGateway.requestOtp(command),
    rejectWithValue,
  }),
);
