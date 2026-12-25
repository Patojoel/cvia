import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { RequestCvTranslationCommand } from "../../../usecases/request-cv-translation/RequestCvTranslationCommand";
import type { RequestCvTranslationResponse } from "../../../usecases/request-cv-translation/RequestCvTranslationResponse";
import type { TailoredCvsWriteGateway } from "../../../gateway/write/TailoredCvsWriteGateway";
import type { AnswerOfferQuestionsCommand } from "../../../usecases/answer-offer-questions/AnswerOfferQuestionsCommand";
import type { AnswerOfferQuestionsResponse } from "../../../usecases/answer-offer-questions/AnswerOfferQuestionsResponse";
import type { RequestOfferComparisonCommand } from "../../../usecases/request-offer-comparison/RequestOfferComparisonCommand";
import type { RequestOfferComparisonResponse } from "../../../usecases/request-offer-comparison/RequestOfferComparisonResponse";
import type { DeleteTailoredCvCommand } from "../../../usecases/delete-tailored-cv/DeleteTailoredCvCommand";
import type { DuplicateTailoredCvCommand } from "../../../usecases/duplicate-tailored-cv/DuplicateTailoredCvCommand";
import type { RenameTailoredCvCommand } from "../../../usecases/rename-tailored-cv/RenameTailoredCvCommand";
import type { RenameTailoredCvResponse } from "../../../usecases/rename-tailored-cv/RenameTailoredCvResponse";
import type { RequestTailoredCvCommand } from "../../../usecases/request-tailored-cv/RequestTailoredCvCommand";
import type { RequestTailoredCvResponse } from "../../../usecases/request-tailored-cv/RequestTailoredCvResponse";
import type { DownloadCoverLetterCommand } from "../../../usecases/download-cover-letter/DownloadCoverLetterCommand";
import type { EditCoverLetterCommand } from "../../../usecases/edit-cover-letter/EditCoverLetterCommand";
import type { EditCoverLetterResponse } from "../../../usecases/edit-cover-letter/EditCoverLetterResponse";
import type { EditTailoredCvCommand } from "../../../usecases/edit-tailored-cv/EditTailoredCvCommand";
import type { EditTailoredCvResponse } from "../../../usecases/edit-tailored-cv/EditTailoredCvResponse";
import type { RequestCoverLetterCommand } from "../../../usecases/request-cover-letter/RequestCoverLetterCommand";
import type { RequestCoverLetterResponse } from "../../../usecases/request-cover-letter/RequestCoverLetterResponse";
import type { RestoreCoverLetterVersionCommand } from "../../../usecases/restore-cover-letter-version/RestoreCoverLetterVersionCommand";
import type { RestoreTailoredCvVersionCommand } from "../../../usecases/restore-tailored-cv-version/RestoreTailoredCvVersionCommand";
import type { UpdateTailoredCvsCommand } from "../../../usecases/update-tailored-cvs/UpdateTailoredCvsCommand";
import type { UpdateTailoredCvsResponse } from "../../../usecases/update-tailored-cvs/UpdateTailoredCvsResponse";
import type { RequestTailoredCvScoreCommand } from "../../../usecases/request-tailored-cv-score/RequestTailoredCvScoreCommand";
import type { RequestTailoredCvScoreResponse } from "../../../usecases/request-tailored-cv-score/RequestTailoredCvScoreResponse";
import { cvsApiRoutes } from "../api-routes/cvs-api-routes";
import { CvsFactory } from "../factory/CvsFactory";
import type {
  RequestCvTranslationApiDto,
  RequestCvTranslationApiRequest,
  AnswerOfferQuestionsApiDto,
  AnswerOfferQuestionsApiRequest,
  RequestOfferComparisonApiDto,
  RequestOfferComparisonApiRequest,
  EditCoverLetterApiDto,
  EditCoverLetterApiRequest,
  EditTailoredCvApiDto,
  EditTailoredCvApiRequest,
  RequestCoverLetterApiDto,
  RequestCoverLetterApiRequest,
  UpdateTailoredCvsApiDto,
  UpdateTailoredCvsApiRequest,
  DuplicateTailoredCvApiRequest,
  RequestTailoredCvScoreApiDto,
  RenameTailoredCvApiDto,
  RenameTailoredCvApiRequest,
  RequestTailoredCvApiDto,
  RequestTailoredCvApiRequest,
} from "../factory/TailoredCvsFactory";

export class HttpTailoredCvsWriteGateway
  extends HttpProvider
  implements TailoredCvsWriteGateway
{
  async requestTailoredCvScore(
    command: RequestTailoredCvScoreCommand,
  ): Promise<RequestTailoredCvScoreResponse> {
    return this.postWithResult<
      RequestTailoredCvScoreApiDto,
      Record<string, never>
    >({
      url: cvsApiRoutes.myTailoredCvScore(command.tailoredCvId),
      command: {},
    });
  }

  async requestOfferComparison(
    command: RequestOfferComparisonCommand,
  ): Promise<RequestOfferComparisonResponse> {
    return this.postWithResult<
      RequestOfferComparisonApiDto,
      RequestOfferComparisonApiRequest
    >({
      url: cvsApiRoutes.offerComparison(command.offerId),
      command: { language: command.language },
    });
  }

  async answerOfferQuestions(
    command: AnswerOfferQuestionsCommand,
  ): Promise<AnswerOfferQuestionsResponse> {
    return this.putWithResult<
      AnswerOfferQuestionsApiDto,
      AnswerOfferQuestionsApiRequest
    >({
      url: cvsApiRoutes.offerAnswers(command.offerId),
      command: { answers: command.answers },
    });
  }

  async requestCvTranslation(
    command: RequestCvTranslationCommand,
  ): Promise<RequestCvTranslationResponse> {
    return this.postWithResult<
      RequestCvTranslationApiDto,
      RequestCvTranslationApiRequest
    >({
      url: cvsApiRoutes.cvTranslations,
      command: {
        id: command.translationId,
        tailoredCvId: command.sourceCvId,
        language: command.language,
      },
      idempotencyKey: command.idempotencyKey,
    });
  }

  async requestTailoredCv(
    command: RequestTailoredCvCommand,
  ): Promise<RequestTailoredCvResponse> {
    return this.postWithResult<
      RequestTailoredCvApiDto,
      RequestTailoredCvApiRequest
    >({
      url: cvsApiRoutes.tailoredCvs,
      command: {
        id: command.tailoredCvId,
        offerId: command.offerId,
        language: command.language,
        letterTone: command.letterTone ?? null,
      },
      idempotencyKey: command.idempotencyKey,
    });
  }

  async renameTailoredCv(
    command: RenameTailoredCvCommand,
  ): Promise<RenameTailoredCvResponse> {
    return this.putWithResult<
      RenameTailoredCvApiDto,
      RenameTailoredCvApiRequest
    >({
      url: cvsApiRoutes.myTailoredCvTitle(command.tailoredCvId),
      command: { version: command.version, title: command.title.trim() },
    });
  }

  async duplicateTailoredCv(
    command: DuplicateTailoredCvCommand,
  ): Promise<void> {
    await this.postWithResult<unknown, DuplicateTailoredCvApiRequest>({
      url: cvsApiRoutes.myTailoredCvCopies(command.tailoredCvId),
      command: { id: command.copyId },
    });
  }

  async deleteTailoredCv(command: DeleteTailoredCvCommand): Promise<void> {
    await this.deleteWithResult({
      url: cvsApiRoutes.myTailoredCv(command.tailoredCvId),
    });
  }

  async editTailoredCv(
    command: EditTailoredCvCommand,
  ): Promise<EditTailoredCvResponse> {
    return this.putWithResult<EditTailoredCvApiDto, EditTailoredCvApiRequest>({
      url: cvsApiRoutes.myTailoredCvDocument(command.tailoredCvId),
      command: {
        version: command.version,
        document: CvsFactory.toDocumentApi(command.document),
      },
    });
  }

  async restoreTailoredCvVersion(
    command: RestoreTailoredCvVersionCommand,
  ): Promise<void> {
    await this.postWithResult<unknown, Record<string, never>>({
      url: cvsApiRoutes.restoreTailoredCvVersion(
        command.tailoredCvId,
        command.versionId,
      ),
      command: {},
    });
  }

  async updateTailoredCvs(
    command: UpdateTailoredCvsCommand,
  ): Promise<UpdateTailoredCvsResponse> {
    return this.postWithResult<
      UpdateTailoredCvsApiDto,
      UpdateTailoredCvsApiRequest
    >({
      url: cvsApiRoutes.tailoredCvUpdates,
      command: { ids: command.tailoredCvIds },
    });
  }

  async requestCoverLetter(
    command: RequestCoverLetterCommand,
  ): Promise<RequestCoverLetterResponse> {
    return this.postWithResult<
      RequestCoverLetterApiDto,
      RequestCoverLetterApiRequest
    >({
      url: cvsApiRoutes.myCoverLetter(command.tailoredCvId),
      command: { tone: command.tone },
      idempotencyKey: command.idempotencyKey,
    });
  }

  async editCoverLetter(
    command: EditCoverLetterCommand,
  ): Promise<EditCoverLetterResponse> {
    return this.putWithResult<EditCoverLetterApiDto, EditCoverLetterApiRequest>(
      {
        url: cvsApiRoutes.myCoverLetter(command.tailoredCvId),
        command: { version: command.version, body: command.body.trim() },
      },
    );
  }

  async restoreCoverLetterVersion(
    command: RestoreCoverLetterVersionCommand,
  ): Promise<void> {
    await this.postWithResult<unknown, Record<string, never>>({
      url: cvsApiRoutes.restoreCoverLetterVersion(
        command.tailoredCvId,
        command.versionId,
      ),
      command: {},
    });
  }

  async downloadCoverLetter(
    command: DownloadCoverLetterCommand,
  ): Promise<string> {
    const blob = await this.download(
      cvsApiRoutes.myCoverLetterDocument(command.tailoredCvId, command.kind),
    );
    return URL.createObjectURL(blob);
  }
}
