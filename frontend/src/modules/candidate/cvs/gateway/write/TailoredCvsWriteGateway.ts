import type { RequestTailoredCvScoreCommand } from "../../usecases/request-tailored-cv-score/RequestTailoredCvScoreCommand";
import type { RequestTailoredCvScoreResponse } from "../../usecases/request-tailored-cv-score/RequestTailoredCvScoreResponse";
import type { AnswerOfferQuestionsCommand } from "../../usecases/answer-offer-questions/AnswerOfferQuestionsCommand";
import type { AnswerOfferQuestionsResponse } from "../../usecases/answer-offer-questions/AnswerOfferQuestionsResponse";
import type { RequestOfferComparisonCommand } from "../../usecases/request-offer-comparison/RequestOfferComparisonCommand";
import type { RequestOfferComparisonResponse } from "../../usecases/request-offer-comparison/RequestOfferComparisonResponse";
import type { DeleteTailoredCvCommand } from "../../usecases/delete-tailored-cv/DeleteTailoredCvCommand";
import type { DuplicateTailoredCvCommand } from "../../usecases/duplicate-tailored-cv/DuplicateTailoredCvCommand";
import type { RenameTailoredCvCommand } from "../../usecases/rename-tailored-cv/RenameTailoredCvCommand";
import type { RenameTailoredCvResponse } from "../../usecases/rename-tailored-cv/RenameTailoredCvResponse";
import type { RequestTailoredCvCommand } from "../../usecases/request-tailored-cv/RequestTailoredCvCommand";
import type { RequestTailoredCvResponse } from "../../usecases/request-tailored-cv/RequestTailoredCvResponse";

import type { RequestCvTranslationCommand } from "../../usecases/request-cv-translation/RequestCvTranslationCommand";
import type { RequestCvTranslationResponse } from "../../usecases/request-cv-translation/RequestCvTranslationResponse";
import type { DownloadCoverLetterCommand } from "../../usecases/download-cover-letter/DownloadCoverLetterCommand";
import type { EditCoverLetterCommand } from "../../usecases/edit-cover-letter/EditCoverLetterCommand";
import type { EditCoverLetterResponse } from "../../usecases/edit-cover-letter/EditCoverLetterResponse";
import type { EditTailoredCvCommand } from "../../usecases/edit-tailored-cv/EditTailoredCvCommand";
import type { EditTailoredCvResponse } from "../../usecases/edit-tailored-cv/EditTailoredCvResponse";
import type { RequestCoverLetterCommand } from "../../usecases/request-cover-letter/RequestCoverLetterCommand";
import type { RequestCoverLetterResponse } from "../../usecases/request-cover-letter/RequestCoverLetterResponse";
import type { RestoreCoverLetterVersionCommand } from "../../usecases/restore-cover-letter-version/RestoreCoverLetterVersionCommand";
import type { RestoreTailoredCvVersionCommand } from "../../usecases/restore-tailored-cv-version/RestoreTailoredCvVersionCommand";
import type { UpdateTailoredCvsCommand } from "../../usecases/update-tailored-cvs/UpdateTailoredCvsCommand";
import type { UpdateTailoredCvsResponse } from "../../usecases/update-tailored-cvs/UpdateTailoredCvsResponse";

/** Port d'écriture des CV adaptés, de leurs versions et de leur lettre. */
export interface TailoredCvsWriteGateway {
  /** UC-097 : 2 crédits, `Idempotency-Key`. */
  requestCvTranslation(
    command: RequestCvTranslationCommand,
  ): Promise<RequestCvTranslationResponse>;
  /** UC-094 : gratuit, limité par jour. */
  requestTailoredCvScore(
    command: RequestTailoredCvScoreCommand,
  ): Promise<RequestTailoredCvScoreResponse>;
  /** UC-068 : gratuit. */
  requestOfferComparison(
    command: RequestOfferComparisonCommand,
  ): Promise<RequestOfferComparisonResponse>;
  /** UC-068 : gratuit ; 409 `OFFER_COMPARISON_OUTDATED` si la phrase lue a changé. */
  answerOfferQuestions(
    command: AnswerOfferQuestionsCommand,
  ): Promise<AnswerOfferQuestionsResponse>;
  /** UC-060 : 3 crédits, `Idempotency-Key`. */
  requestTailoredCv(
    command: RequestTailoredCvCommand,
  ): Promise<RequestTailoredCvResponse>;
  renameTailoredCv(
    command: RenameTailoredCvCommand,
  ): Promise<RenameTailoredCvResponse>;
  duplicateTailoredCv(command: DuplicateTailoredCvCommand): Promise<void>;
  deleteTailoredCv(command: DeleteTailoredCvCommand): Promise<void>;
  editTailoredCv(
    command: EditTailoredCvCommand,
  ): Promise<EditTailoredCvResponse>;
  restoreTailoredCvVersion(
    command: RestoreTailoredCvVersionCommand,
  ): Promise<void>;
  updateTailoredCvs(
    command: UpdateTailoredCvsCommand,
  ): Promise<UpdateTailoredCvsResponse>;
  /** UC-062 : 2 crédits, `Idempotency-Key`. */
  requestCoverLetter(
    command: RequestCoverLetterCommand,
  ): Promise<RequestCoverLetterResponse>;
  editCoverLetter(
    command: EditCoverLetterCommand,
  ): Promise<EditCoverLetterResponse>;
  restoreCoverLetterVersion(
    command: RestoreCoverLetterVersionCommand,
  ): Promise<void>;
  /** UC-062 R6 : une adresse `blob:` à libérer après usage. */
  downloadCoverLetter(command: DownloadCoverLetterCommand): Promise<string>;
}
