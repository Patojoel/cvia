import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { answerOfferQuestionsAsync } from "../../usecases/answer-offer-questions/AnswerOfferQuestionsAsync";
import { deleteGlobalCvAsync } from "../../usecases/delete-global-cv/DeleteGlobalCvAsync";
import { deleteTailoredCvAsync } from "../../usecases/delete-tailored-cv/DeleteTailoredCvAsync";
import { duplicateTailoredCvAsync } from "../../usecases/duplicate-tailored-cv/DuplicateTailoredCvAsync";
import { editCoverLetterAsync } from "../../usecases/edit-cover-letter/EditCoverLetterAsync";
import { editGlobalCvAsync } from "../../usecases/edit-global-cv/EditGlobalCvAsync";
import { editTailoredCvAsync } from "../../usecases/edit-tailored-cv/EditTailoredCvAsync";
import { renameTailoredCvAsync } from "../../usecases/rename-tailored-cv/RenameTailoredCvAsync";
import { restoreCoverLetterVersionAsync } from "../../usecases/restore-cover-letter-version/RestoreCoverLetterVersionAsync";
import { restoreTailoredCvVersionAsync } from "../../usecases/restore-tailored-cv-version/RestoreTailoredCvVersionAsync";
import { updateTailoredCvsAsync } from "../../usecases/update-tailored-cvs/UpdateTailoredCvsAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const cvsSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(answerOfferQuestionsAsync, "success.answersSaved"),
  announceWhen(deleteGlobalCvAsync, "success.globalCvDeleted"),
  announceWhen(deleteTailoredCvAsync, "success.tailoredCvDeleted"),
  announceWhen(duplicateTailoredCvAsync, "success.tailoredCvDuplicated"),
  announceWhen(editCoverLetterAsync, "success.letterSaved"),
  announceWhen(
    editGlobalCvAsync,
    ({ announcement }) => announcement ?? "success.globalCvSaved",
  ),
  announceWhen(editTailoredCvAsync, "success.tailoredCvSaved"),
  announceWhen(renameTailoredCvAsync, "success.tailoredCvRenamed"),
  announceWhen(restoreCoverLetterVersionAsync, "success.letterRestored"),
  announceWhen(restoreTailoredCvVersionAsync, "success.versionRestored"),
  announceWhen(updateTailoredCvsAsync, (_command, { updated }) => ({
    id: "success.tailoredCvsUpdated",
    values: { count: updated },
  })),
];
