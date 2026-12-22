import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { CvStyle } from "../../models/CvStyle";
import type { SaveCvStyleCommand } from "./SaveCvStyleCommand";

/** UC-048 : mémorise l'apparence, gratuit ; rend l'apparence enregistrée. */
export const saveCvStyleAsync = createAppAsyncThunk<
  CvStyle,
  SaveCvStyleCommand
>("documents/saveCvStyle", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.documents.documentsWriteGateway.saveCvStyle(command),
    rejectWithValue,
  }),
);
