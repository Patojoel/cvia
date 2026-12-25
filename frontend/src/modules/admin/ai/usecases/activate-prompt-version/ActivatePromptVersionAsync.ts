import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { ActivatePromptVersionCommand } from "./ActivatePromptVersionCommand";

/** UC-084 : choisit la version utilisée par les prochaines tâches. */
export const activatePromptVersionAsync = createAppAsyncThunk<
  void,
  ActivatePromptVersionCommand
>("admin/activatePromptVersion", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: extra.admin.ai.aiWriteGateway.activatePromptVersion(command),
    rejectWithValue,
  }),
);
