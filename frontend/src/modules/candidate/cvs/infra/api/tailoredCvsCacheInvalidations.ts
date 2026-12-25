import { invalidateWhen } from "@/app/store/invalidate-when";

import type { CoverLetter } from "../../models/CoverLetter";
import type { TailoredCvScore } from "../../models/scores";
import type { TailoredCv } from "../../models/TailoredCv";
import { requestTailoredCvScoreAsync } from "../../usecases/request-tailored-cv-score/RequestTailoredCvScoreAsync";
import { answerOfferQuestionsAsync } from "../../usecases/answer-offer-questions/AnswerOfferQuestionsAsync";
import { requestOfferComparisonAsync } from "../../usecases/request-offer-comparison/RequestOfferComparisonAsync";
import { deleteTailoredCvAsync } from "../../usecases/delete-tailored-cv/DeleteTailoredCvAsync";
import { duplicateTailoredCvAsync } from "../../usecases/duplicate-tailored-cv/DuplicateTailoredCvAsync";
import { editCoverLetterAsync } from "../../usecases/edit-cover-letter/EditCoverLetterAsync";
import { editGlobalCvAsync } from "../../usecases/edit-global-cv/EditGlobalCvAsync";
import { editTailoredCvAsync } from "../../usecases/edit-tailored-cv/EditTailoredCvAsync";
import { renameTailoredCvAsync } from "../../usecases/rename-tailored-cv/RenameTailoredCvAsync";
import { requestCvTranslationAsync } from "../../usecases/request-cv-translation/RequestCvTranslationAsync";
import { requestCoverLetterAsync } from "../../usecases/request-cover-letter/RequestCoverLetterAsync";
import { requestTailoredCvAsync } from "../../usecases/request-tailored-cv/RequestTailoredCvAsync";
import { restoreCoverLetterVersionAsync } from "../../usecases/restore-cover-letter-version/RestoreCoverLetterVersionAsync";
import { restoreTailoredCvVersionAsync } from "../../usecases/restore-tailored-cv-version/RestoreTailoredCvVersionAsync";
import { updateTailoredCvsAsync } from "../../usecases/update-tailored-cvs/UpdateTailoredCvsAsync";
import { tailoredCvsApi } from "./tailoredCvsApi";

const MY_CREDITS = { type: "Credits" as const, id: "MINE" };
const MY_GLOBAL_CV = { type: "GlobalCv" as const, id: "MINE" };
const LIST = { type: "TailoredCvs" as const, id: "LIST" };
const UPDATES = { type: "TailoredCvs" as const, id: "UPDATES" };

/**
 * Ce que chaque écriture des CV adaptés et des lettres change. Une génération
 * (ou une écriture de lettre) lue terminée tient lieu de commande : le solde
 * (débit ou crédits rendus), la liste, les versions.
 */
export const tailoredCvsCacheInvalidations = [
  // UC-068 : un oui change le CV global, donc le score et les CV à mettre à jour.
  invalidateWhen(requestOfferComparisonAsync, ["OfferComparisons"]),
  invalidateWhen(answerOfferQuestionsAsync, [
    "OfferComparisons",
    MY_GLOBAL_CV,
    UPDATES,
  ]),
  // Les crédits sont réservés : le solde baisse tout de suite.
  invalidateWhen(requestCvTranslationAsync, [MY_CREDITS, LIST]),
  invalidateWhen(requestTailoredCvAsync, [MY_CREDITS, LIST, "CoverLetters"]),
  invalidateWhen(renameTailoredCvAsync, ["TailoredCvs"]),
  invalidateWhen(duplicateTailoredCvAsync, [LIST, UPDATES]),
  invalidateWhen(deleteTailoredCvAsync, [LIST, UPDATES]),
  // UC-064, UC-065, UC-067 : le contenu, le score et l'historique changent.
  invalidateWhen(editTailoredCvAsync, ["TailoredCvs", "CvVersions"]),
  invalidateWhen(restoreTailoredCvVersionAsync, ["TailoredCvs", "CvVersions"]),
  invalidateWhen(updateTailoredCvsAsync, ["TailoredCvs", "CvVersions"]),
  // UC-067 R1 : un CV global enregistré peut rendre des CV adaptés à mettre à jour.
  invalidateWhen(editGlobalCvAsync, [UPDATES]),
  // UC-062.
  invalidateWhen(requestCoverLetterAsync, [MY_CREDITS, "CoverLetters"]),
  invalidateWhen(editCoverLetterAsync, ["CoverLetters", "CvVersions"]),
  invalidateWhen(restoreCoverLetterVersionAsync, [
    "CoverLetters",
    "CvVersions",
  ]),
  // UC-094 : le calcul est lancé ; une fois fini, les cartes montrent la note.
  invalidateWhen(requestTailoredCvScoreAsync, ["CvScores"]),
  invalidateWhen<TailoredCvScore>(
    {
      fulfilled: {
        match: tailoredCvsApi.endpoints.getMyTailoredCvScore.matchFulfilled,
      },
    },
    [LIST],
    (score) => score.status === "ready",
  ),
  invalidateWhen<CoverLetter>(
    {
      fulfilled: {
        match: tailoredCvsApi.endpoints.getMyCoverLetter.matchFulfilled,
      },
    },
    [MY_CREDITS, "CvVersions"],
    (letter) => letter.status !== "writing",
  ),
  // UC-063 : la génération depuis le brouillon crée aussi le CV global.
  invalidateWhen<TailoredCv>(
    {
      fulfilled: {
        match: tailoredCvsApi.endpoints.getMyTailoredCv.matchFulfilled,
      },
    },
    [MY_CREDITS, LIST, UPDATES, MY_GLOBAL_CV, "CvVersions"],
    (cv) => cv.status !== "generating",
  ),
];
