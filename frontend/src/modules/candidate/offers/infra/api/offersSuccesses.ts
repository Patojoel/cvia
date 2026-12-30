import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { correctJobOfferSheetAsync } from "../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const offersSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(correctJobOfferSheetAsync, "success.offerSheetSaved"),
];
