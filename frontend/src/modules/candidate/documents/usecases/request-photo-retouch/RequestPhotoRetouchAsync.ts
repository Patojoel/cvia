import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { RequestPhotoRetouchCommand } from "./RequestPhotoRetouchCommand";
import type { RequestPhotoRetouchResponse } from "./RequestPhotoRetouchResponse";

/** UC-046 : réserve 3 crédits et lance la retouche ; débit à la livraison, rendus en cas d'échec. */
export const requestPhotoRetouchAsync = createAppAsyncThunk<
  RequestPhotoRetouchResponse,
  RequestPhotoRetouchCommand
>("documents/requestPhotoRetouch", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.documents.documentsWriteGateway.requestPhotoRetouch(
        command,
      ),
    rejectWithValue,
  }),
);
