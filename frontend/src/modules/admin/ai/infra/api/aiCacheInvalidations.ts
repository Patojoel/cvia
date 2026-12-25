import { invalidateWhen } from "@/app/store/invalidate-when";
import { invalidateOnConflict } from "@/modules/admin/config/invalidateOnConflict";

import { activatePromptVersionAsync } from "../../usecases/activate-prompt-version/ActivatePromptVersionAsync";

export const adminAiCacheInvalidations = [
  invalidateWhen<void>(activatePromptVersionAsync, [
    "AdminPrompts",
    { type: "AdminAudit", id: "LIST" },
  ]),
  // RC5 : un autre admin a changé de version entre-temps.
  invalidateOnConflict(activatePromptVersionAsync, ["AdminPrompts"]),
];
