import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import { nationalDigits } from "../../models/phoneNumber";
import type { RequestOtpResponse } from "../request-otp/RequestOtpResponse";
import type { RequestPhoneNumberCodeCommand } from "./RequestPhoneNumberCodeCommand";

/** UC-012 : envoie le code d'ajout au numéro, dans la langue du compte. */
export const requestPhoneNumberCodeAsync = createAppAsyncThunk<
  RequestOtpResponse,
  RequestPhoneNumberCodeCommand
>("auth/requestPhoneNumberCode", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.auth.authWriteGateway.requestPhoneNumberCode({
      ...command,
      nationalNumber: nationalDigits(command.nationalNumber),
    }),
    rejectWithValue,
  }),
);
