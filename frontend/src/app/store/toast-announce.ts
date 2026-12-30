import { toast } from "@/components/ui/toast";

import type { Announce } from "./announce-when";

export const SUCCESS_TOAST_MS = 4000;

/** Le toast de succès ; `ToastList` traduit la clé dans la langue affichée. */
export const announceSuccess: Announce = (success) => {
  toast.add({ type: "success", timeout: SUCCESS_TOAST_MS, data: success });
};
