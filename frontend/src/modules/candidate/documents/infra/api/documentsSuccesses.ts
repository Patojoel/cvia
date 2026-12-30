import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { chooseCvPhotoAsync } from "../../usecases/choose-cv-photo/ChooseCvPhotoAsync";
import { deleteCvPhotoAsync } from "../../usecases/delete-cv-photo/DeleteCvPhotoAsync";
import { uploadCvPhotoAsync } from "../../usecases/upload-cv-photo/UploadCvPhotoAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const documentsSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(chooseCvPhotoAsync, "success.photoChosen"),
  announceWhen(deleteCvPhotoAsync, "success.photoDeleted"),
  announceWhen(uploadCvPhotoAsync, "success.photoSaved"),
];
