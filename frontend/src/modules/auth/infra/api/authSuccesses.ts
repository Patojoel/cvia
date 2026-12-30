import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { addPhoneNumberAsync } from "../../usecases/add-phone-number/AddPhoneNumberAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const authSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(addPhoneNumberAsync, "success.phoneAdded"),
];
