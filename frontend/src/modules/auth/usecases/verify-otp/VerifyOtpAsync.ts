import { api } from "@/app/store/api";
import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { VerifyOtpCommand } from "./VerifyOtpCommand";
import type { VerifyOtpResponse } from "./VerifyOtpResponse";

/**
 * UC-003 : vérifie le code. L'API pose les cookies de session et crée le
 * compte la première fois ; le compte connecté (`GET /me`) est relu ensuite.
 */
export const verifyOtpAsync = createAppAsyncThunk<
  VerifyOtpResponse,
  VerifyOtpCommand
>("auth/verifyOtp", (command, { dispatch, extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.auth.authWriteGateway.verifyOtp(command),
    rejectWithValue,
    onSuccess: () => {
      dispatch(api.util.invalidateTags([{ type: "Session", id: "ME" }]));
    },
  }),
);
