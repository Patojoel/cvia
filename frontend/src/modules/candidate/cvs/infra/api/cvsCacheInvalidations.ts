import { invalidateWhen } from "@/app/store/invalidate-when";

import type { AiJob } from "../../models/AiJob";
import { completeCvDraftAsync } from "../../usecases/complete-cv-draft/CompleteCvDraftAsync";
import { confirmCvImportAsync } from "../../usecases/confirm-cv-import/ConfirmCvImportAsync";
import { deleteGlobalCvAsync } from "../../usecases/delete-global-cv/DeleteGlobalCvAsync";
import { editGlobalCvAsync } from "../../usecases/edit-global-cv/EditGlobalCvAsync";
import { saveCvDraftAsync } from "../../usecases/save-cv-draft/SaveCvDraftAsync";
import { requestCvImprovementAsync } from "../../usecases/request-cv-improvement/RequestCvImprovementAsync";
import { startCvImportAsync } from "../../usecases/start-cv-import/StartCvImportAsync";
import { cvsApi } from "./cvsApi";

const MY_CREDITS = { type: "Credits" as const, id: "MINE" };
const MY_GLOBAL_CV = { type: "GlobalCv" as const, id: "MINE" };
const MY_DRAFT = { type: "CvDraft" as const, id: "MINE" };

/**
 * Ce que chaque écriture du module change. Une tâche lue terminée tient lieu
 * de commande : réussie, le CV global (ou l'import) et le solde se relisent ;
 * échouée, le solde (crédits rendus).
 */
export const cvsCacheInvalidations = [
  invalidateWhen(saveCvDraftAsync, [MY_DRAFT]),
  // Les crédits sont réservés : le solde baisse tout de suite.
  invalidateWhen(completeCvDraftAsync, [MY_CREDITS]),
  invalidateWhen(startCvImportAsync, [MY_CREDITS]),
  invalidateWhen(requestCvImprovementAsync, [MY_CREDITS]),
  invalidateWhen(confirmCvImportAsync, [MY_GLOBAL_CV, MY_DRAFT]),
  // UC-035 R10 : le score se recalcule après chaque enregistrement.
  invalidateWhen(editGlobalCvAsync, [MY_GLOBAL_CV]),
  // UC-037 : le CV, sa photo, son brouillon et sa mise en page partent ensemble.
  invalidateWhen(deleteGlobalCvAsync, [
    MY_GLOBAL_CV,
    MY_DRAFT,
    { type: "CvPhoto" as const, id: "MINE" },
    { type: "CvLayout" as const, id: "MINE" },
  ]),
  invalidateWhen<AiJob>(
    { fulfilled: { match: cvsApi.endpoints.getMyAiJob.matchFulfilled } },
    [MY_CREDITS, MY_GLOBAL_CV, MY_DRAFT],
    (job) => job.status !== "pending",
  ),
];
