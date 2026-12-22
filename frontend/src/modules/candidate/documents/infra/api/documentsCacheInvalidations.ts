import { invalidateWhen } from "@/app/store/invalidate-when";
import type { AiJob } from "@/modules/candidate/cvs/models/AiJob";
import { cvsApi } from "@/modules/candidate/cvs/infra/api/cvsApi";

import { chooseCvPhotoAsync } from "../../usecases/choose-cv-photo/ChooseCvPhotoAsync";
import { deleteCvPhotoAsync } from "../../usecases/delete-cv-photo/DeleteCvPhotoAsync";
import { requestPhotoRetouchAsync } from "../../usecases/request-photo-retouch/RequestPhotoRetouchAsync";
import { saveCvLayoutAsync } from "../../usecases/save-cv-layout/SaveCvLayoutAsync";
import { saveCvStyleAsync } from "../../usecases/save-cv-style/SaveCvStyleAsync";
import { uploadCvPhotoAsync } from "../../usecases/upload-cv-photo/UploadCvPhotoAsync";

const MY_PHOTO = { type: "CvPhoto" as const, id: "MINE" };
const MY_LAYOUT = { type: "CvLayout" as const, id: "MINE" };
const MY_STYLE = { type: "CvStyle" as const, id: "MINE" };
const MY_CREDITS = { type: "Credits" as const, id: "MINE" };

/**
 * Ce que chaque écriture change. L'image et l'aperçu se relisent d'eux-mêmes :
 * leur argument porte la version de la photo. Une retouche terminée (tâche
 * lue réussie ou échouée) change la photo.
 */
export const documentsCacheInvalidations = [
  invalidateWhen(uploadCvPhotoAsync, [MY_PHOTO]),
  invalidateWhen(deleteCvPhotoAsync, [MY_PHOTO]),
  invalidateWhen(chooseCvPhotoAsync, [MY_PHOTO]),
  // Les 3 crédits sont réservés : le solde baisse tout de suite.
  invalidateWhen(requestPhotoRetouchAsync, [MY_CREDITS]),
  invalidateWhen(saveCvLayoutAsync, [MY_LAYOUT]),
  invalidateWhen(saveCvStyleAsync, [MY_STYLE]),
  invalidateWhen<AiJob>(
    { fulfilled: { match: cvsApi.endpoints.getMyAiJob.matchFulfilled } },
    [MY_PHOTO],
    (job) => job.kind === "photo.retouch" && job.status !== "pending",
  ),
];
