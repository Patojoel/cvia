import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { adjustCreditsAsync } from "../../usecases/adjust-credits/AdjustCreditsAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const adminAccountsSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(adjustCreditsAsync, "success.correctionSaved"),
];
