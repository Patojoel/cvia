import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { closePublicLinkAsync } from "../../usecases/close-public-link/ClosePublicLinkAsync";
import { savePublicLinkAsync } from "../../usecases/save-public-link/SavePublicLinkAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const sharingSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(closePublicLinkAsync, "success.linkClosed"),
  announceWhen(savePublicLinkAsync, "success.linkSaved"),
];
