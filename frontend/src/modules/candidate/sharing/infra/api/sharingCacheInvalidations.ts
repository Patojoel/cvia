import { invalidateWhen } from "@/app/store/invalidate-when";

import { deleteGlobalCvAsync } from "../../../cvs/usecases/delete-global-cv/DeleteGlobalCvAsync";
import { deleteTailoredCvAsync } from "../../../cvs/usecases/delete-tailored-cv/DeleteTailoredCvAsync";
import { closePublicLinkAsync } from "../../usecases/close-public-link/ClosePublicLinkAsync";
import { savePublicLinkAsync } from "../../usecases/save-public-link/SavePublicLinkAsync";

const LINKS = { type: "PublicLinks" as const, id: "LIST" };

export const sharingCacheInvalidations = [
  invalidateWhen(savePublicLinkAsync, [LINKS]),
  invalidateWhen(closePublicLinkAsync, [LINKS]),
  // UC-100 R5 : le serveur ferme les liens d'un CV supprimé.
  invalidateWhen(deleteGlobalCvAsync, [LINKS]),
  invalidateWhen(deleteTailoredCvAsync, [LINKS]),
];
