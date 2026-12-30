import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { activatePromptVersionAsync } from "../../usecases/activate-prompt-version/ActivatePromptVersionAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const adminAiSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(activatePromptVersionAsync, "success.promptActivated"),
];
