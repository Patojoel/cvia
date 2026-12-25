import HttpException from "@/shared/exceptions/HttpException";

import type { TailoredCvScore } from "../../models/scores";
import type { RequestCvTranslationCommand } from "../../usecases/request-cv-translation/RequestCvTranslationCommand";
import type { RequestCvTranslationResponse } from "../../usecases/request-cv-translation/RequestCvTranslationResponse";
import type { RequestTailoredCvScoreCommand } from "../../usecases/request-tailored-cv-score/RequestTailoredCvScoreCommand";
import type { RequestTailoredCvScoreResponse } from "../../usecases/request-tailored-cv-score/RequestTailoredCvScoreResponse";
import type { TailoredCvsReadGateway } from "../../gateway/read/TailoredCvsReadGateway";
import type { TailoredCvsWriteGateway } from "../../gateway/write/TailoredCvsWriteGateway";
import type { CoverLetter } from "../../models/CoverLetter";
import type { CvVersion } from "../../models/CvVersion";
import type { OfferComparison } from "../../models/OfferComparison";
import type { TailoredCv, TailoredCvCard } from "../../models/TailoredCv";
import type { AnswerOfferQuestionsCommand } from "../../usecases/answer-offer-questions/AnswerOfferQuestionsCommand";
import type { AnswerOfferQuestionsResponse } from "../../usecases/answer-offer-questions/AnswerOfferQuestionsResponse";
import type { RequestOfferComparisonCommand } from "../../usecases/request-offer-comparison/RequestOfferComparisonCommand";
import type { RequestOfferComparisonResponse } from "../../usecases/request-offer-comparison/RequestOfferComparisonResponse";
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
import type { DeleteTailoredCvCommand } from "../../usecases/delete-tailored-cv/DeleteTailoredCvCommand";
import type { DuplicateTailoredCvCommand } from "../../usecases/duplicate-tailored-cv/DuplicateTailoredCvCommand";
import type { RenameTailoredCvCommand } from "../../usecases/rename-tailored-cv/RenameTailoredCvCommand";
import type { RenameTailoredCvResponse } from "../../usecases/rename-tailored-cv/RenameTailoredCvResponse";
import type { RequestTailoredCvCommand } from "../../usecases/request-tailored-cv/RequestTailoredCvCommand";
import type { RequestTailoredCvResponse } from "../../usecases/request-tailored-cv/RequestTailoredCvResponse";

/** Fake écrit à la main : CV et cartes réglables, compteurs d'appels. */
export class FakeTailoredCvsReadGateway implements TailoredCvsReadGateway {
  cvs = new Map<string, TailoredCv>();
  cards: TailoredCvCard[] = [];
  updates: TailoredCvCard[] = [];
  letters = new Map<string, CoverLetter>();
  versions = new Map<string, CvVersion[]>();
  comparisons = new Map<string, OfferComparison>();
  scores = new Map<string, TailoredCvScore>();
  calls = {
    cv: 0,
    list: 0,
    letter: 0,
    versions: 0,
    updates: 0,
    comparison: 0,
    score: 0,
  };

  async getMyTailoredCvScore(tailoredCvId: string): Promise<TailoredCvScore> {
    this.calls.score++;
    return (
      this.scores.get(tailoredCvId) ?? {
        status: "none",
        lastValue: null,
        before: null,
        after: null,
      }
    );
  }

  async getMyOfferComparison(offerId: string): Promise<OfferComparison> {
    this.calls.comparison++;
    return (
      this.comparisons.get(offerId) ?? {
        status: "none",
        demands: [],
        answers: [],
        places: [],
        isFar: false,
        score: null,
      }
    );
  }

  async getMyTailoredCv(id: string): Promise<TailoredCv> {
    this.calls.cv++;
    const cv = this.cvs.get(id);
    if (!cv)
      throw new HttpException({
        status: 404,
        message: "Not Found",
        code: "TAILORED_CV_NOT_FOUND",
      });
    return cv;
  }

  async listMyTailoredCvs(): Promise<TailoredCvCard[]> {
    this.calls.list++;
    return this.cards;
  }

  async getMyCoverLetter(id: string): Promise<CoverLetter> {
    this.calls.letter++;
    const letter = this.letters.get(id);
    if (!letter)
      throw new HttpException({
        status: 404,
        message: "Not Found",
        code: "COVER_LETTER_NOT_FOUND",
      });
    return letter;
  }

  async listMyVersions(id: string, letter: boolean): Promise<CvVersion[]> {
    this.calls.versions++;
    return this.versions.get(`${letter ? "letter" : "cv"}:${id}`) ?? [];
  }

  async listMyTailoredCvUpdates(): Promise<TailoredCvCard[]> {
    this.calls.updates++;
    return this.updates;
  }
}

/** Fake écrit à la main : garde les commandes reçues. */
export class FakeTailoredCvsWriteGateway implements TailoredCvsWriteGateway {
  requests: RequestTailoredCvCommand[] = [];
  comparisons: RequestOfferComparisonCommand[] = [];
  answers: AnswerOfferQuestionsCommand[] = [];

  scoreRequests: RequestTailoredCvScoreCommand[] = [];

  async requestTailoredCvScore(
    command: RequestTailoredCvScoreCommand,
  ): Promise<RequestTailoredCvScoreResponse> {
    this.scoreRequests.push(command);
    return { tailoredCvId: command.tailoredCvId, jobId: "job-score-1" };
  }

  async requestOfferComparison(
    command: RequestOfferComparisonCommand,
  ): Promise<RequestOfferComparisonResponse> {
    this.comparisons.push(command);
    return { offerId: command.offerId, jobId: "job-4" };
  }

  async answerOfferQuestions(
    command: AnswerOfferQuestionsCommand,
  ): Promise<AnswerOfferQuestionsResponse> {
    this.answers.push(command);
    return { offerId: command.offerId, isGlobalCvEnriched: true };
  }
  translations: RequestCvTranslationCommand[] = [];

  async requestCvTranslation(
    command: RequestCvTranslationCommand,
  ): Promise<RequestCvTranslationResponse> {
    this.translations.push(command);
    return {
      tailoredCvId: command.translationId,
      jobId: "job-5",
      credits: 2,
    };
  }

  renames: RenameTailoredCvCommand[] = [];
  copies: DuplicateTailoredCvCommand[] = [];
  deletions: DeleteTailoredCvCommand[] = [];

  async requestTailoredCv(
    command: RequestTailoredCvCommand,
  ): Promise<RequestTailoredCvResponse> {
    this.requests.push(command);
    return { tailoredCvId: command.tailoredCvId, jobId: "job-1", credits: 3 };
  }

  async renameTailoredCv(
    command: RenameTailoredCvCommand,
  ): Promise<RenameTailoredCvResponse> {
    this.renames.push(command);
    return {
      tailoredCvId: command.tailoredCvId,
      version: command.version + 1,
      title: command.title,
    };
  }

  async duplicateTailoredCv(
    command: DuplicateTailoredCvCommand,
  ): Promise<void> {
    this.copies.push(command);
  }

  async deleteTailoredCv(command: DeleteTailoredCvCommand): Promise<void> {
    this.deletions.push(command);
  }

  edits: EditTailoredCvCommand[] = [];
  restores: RestoreTailoredCvVersionCommand[] = [];
  updates: UpdateTailoredCvsCommand[] = [];
  letters: RequestCoverLetterCommand[] = [];
  letterEdits: EditCoverLetterCommand[] = [];
  letterRestores: RestoreCoverLetterVersionCommand[] = [];
  downloads: DownloadCoverLetterCommand[] = [];

  async editTailoredCv(
    command: EditTailoredCvCommand,
  ): Promise<EditTailoredCvResponse> {
    this.edits.push(command);
    return {
      tailoredCvId: command.tailoredCvId,
      version: command.version + 1,
    };
  }

  async restoreTailoredCvVersion(
    command: RestoreTailoredCvVersionCommand,
  ): Promise<void> {
    this.restores.push(command);
  }

  async updateTailoredCvs(
    command: UpdateTailoredCvsCommand,
  ): Promise<UpdateTailoredCvsResponse> {
    this.updates.push(command);
    return { updated: command.tailoredCvIds.length };
  }

  async requestCoverLetter(
    command: RequestCoverLetterCommand,
  ): Promise<RequestCoverLetterResponse> {
    this.letters.push(command);
    return { tailoredCvId: command.tailoredCvId, jobId: "job-3", credits: 2 };
  }

  async editCoverLetter(
    command: EditCoverLetterCommand,
  ): Promise<EditCoverLetterResponse> {
    this.letterEdits.push(command);
    return { tailoredCvId: command.tailoredCvId, version: command.version + 1 };
  }

  async restoreCoverLetterVersion(
    command: RestoreCoverLetterVersionCommand,
  ): Promise<void> {
    this.letterRestores.push(command);
  }

  async downloadCoverLetter(
    command: DownloadCoverLetterCommand,
  ): Promise<string> {
    this.downloads.push(command);
    return "blob:letter";
  }
}
