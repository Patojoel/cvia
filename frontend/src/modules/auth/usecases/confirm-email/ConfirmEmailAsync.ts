import { api } from "@/app/store/api";
import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ConfirmEmailCommand } from "./ConfirmEmailCommand";

/** UC-009 : confirme l'adresse, avec ou sans session sur cet appareil (C1). */
export const confirmEmailAsync = createAppAsyncThunk<void, ConfirmEmailCommand>(
  "auth/confirmEmail",
  (command, { dispatch, extra, rejectWithValue }) =>
    apiMiddleware({
      apiCall: extra.auth.authWriteGateway.confirmEmail(command),
      rejectWithValue,
      onSuccess: () => {
        dispatch(api.util.invalidateTags([{ type: "Session", id: "ME" }]));
      },
    }),
);
