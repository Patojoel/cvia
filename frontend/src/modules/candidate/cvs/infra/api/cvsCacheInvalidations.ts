import { invalidateWhen } from "@/app/store/invalidate-when";

import type { AiJob } from "../../models/AiJob";
import { createGlobalCvAsync } from "../../usecases/create-global-cv/CreateGlobalCvAsync";
import { deleteGlobalCvAsync } from "../../usecases/delete-global-cv/DeleteGlobalCvAsync";
import { editGlobalCvAsync } from "../../usecases/edit-global-cv/EditGlobalCvAsync";
import { saveCvDraftAsync } from "../../usecases/save-cv-draft/SaveCvDraftAsync";
import { requestCvImprovementAsync } from "../../usecases/request-cv-improvement/RequestCvImprovementAsync";
import { requestGlobalCvScoreAsync } from "../../usecases/request-global-cv-score/RequestGlobalCvScoreAsync";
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
  // UC-095 : le calcul est lancé, la note passe à « en cours ».
  invalidateWhen(requestGlobalCvScoreAsync, [
    { type: "CvScores" as const, id: "GLOBAL" },
  ]),
  // UC-038 : le CV existe, son brouillon est effacé.
  invalidateWhen(createGlobalCvAsync, [MY_GLOBAL_CV, MY_DRAFT]),
  // Les crédits sont réservés : le solde baisse tout de suite.
  invalidateWhen(startCvImportAsync, [MY_CREDITS]),
  invalidateWhen(requestCvImprovementAsync, [MY_CREDITS]),
  // UC-035 R10 : le score se recalcule après chaque enregistrement.
  invalidateWhen(editGlobalCvAsync, [MY_GLOBAL_CV]),
  // UC-037 : le CV, sa photo et sa mise en page partent ensemble ; le brouillon garde l'identité.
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
