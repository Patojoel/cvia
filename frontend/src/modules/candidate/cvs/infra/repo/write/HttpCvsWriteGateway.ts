import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { CvsWriteGateway } from "../../../gateway/write/CvsWriteGateway";
import type { CreateGlobalCvCommand } from "../../../usecases/create-global-cv/CreateGlobalCvCommand";
import type { EditGlobalCvCommand } from "../../../usecases/edit-global-cv/EditGlobalCvCommand";
import type { EditGlobalCvResponse } from "../../../usecases/edit-global-cv/EditGlobalCvResponse";
import type { RequestCvImprovementCommand } from "../../../usecases/request-cv-improvement/RequestCvImprovementCommand";
import type { RequestCvImprovementResponse } from "../../../usecases/request-cv-improvement/RequestCvImprovementResponse";
import type { RewriteTextCommand } from "../../../usecases/rewrite-text/RewriteTextCommand";
import type { SaveCvDraftCommand } from "../../../usecases/save-cv-draft/SaveCvDraftCommand";
import type { AiJobStartedResponse } from "../../../usecases/start-cv-import/AiJobStartedResponse";
import type { StartCvImportCommand } from "../../../usecases/start-cv-import/StartCvImportCommand";
import type { TranscribeAudioCommand } from "../../../usecases/transcribe-audio/TranscribeAudioCommand";
import type { RequestGlobalCvScoreResponse } from "../../../usecases/request-global-cv-score/RequestGlobalCvScoreResponse";
import { cvsApiRoutes } from "../api-routes/cvs-api-routes";
import {
  CvsFactory,
  type RequestGlobalCvScoreApiDto,
  type AiJobStartedApiDto,
  type CreateGlobalCvApiRequest,
  type EditGlobalCvApiDto,
  type EditGlobalCvApiRequest,
  type RequestCvImprovementApiDto,
  type RequestCvImprovementApiRequest,
  type RewriteTextApiDto,
  type RewriteTextApiRequest,
  type SaveCvDraftApiRequest,
  type TranscribeAudioApiDto,
} from "../factory/CvsFactory";

export class HttpCvsWriteGateway
  extends HttpProvider
  implements CvsWriteGateway
{
  async requestGlobalCvScore(): Promise<RequestGlobalCvScoreResponse> {
    return this.postWithResult<
      RequestGlobalCvScoreApiDto,
      Record<string, never>
    >({ url: cvsApiRoutes.myCvScore, command: {} });
  }

  async saveCvDraft(command: SaveCvDraftCommand): Promise<void> {
    await this.putWithResult<unknown, SaveCvDraftApiRequest>({
      url: cvsApiRoutes.myCvDraft,
      command: CvsFactory.toSaveDraftApi(command),
    });
  }

  async createGlobalCv(command: CreateGlobalCvCommand): Promise<void> {
    await this.postWithResult<unknown, CreateGlobalCvApiRequest>({
      url: cvsApiRoutes.myCv,
      command: CvsFactory.toCreateApi(command),
    });
  }

  async rewriteText(command: RewriteTextCommand): Promise<string[]> {
    const body = await this.postWithResult<
      RewriteTextApiDto,
      RewriteTextApiRequest
    >({
      url: cvsApiRoutes.rewrites,
      command,
    });
    return [...body.lines];
  }

  async transcribeAudio(command: TranscribeAudioCommand): Promise<string> {
    const data = new FormData();
    data.append("language", command.language);
    data.append("audio", command.audio, "reponse");
    const body = await this.postFileWithResult<TranscribeAudioApiDto>({
      url: cvsApiRoutes.transcriptions,
      data,
    });
    return body.text;
  }

  async startCvImport(
    command: StartCvImportCommand,
  ): Promise<AiJobStartedResponse> {
    const data = new FormData();
    data.append("file", command.file, command.fileName);
    const body = await this.postFileWithResult<AiJobStartedApiDto>({
      url: cvsApiRoutes.imports,
      data,
      idempotencyKey: command.idempotencyKey,
    });
    return { jobId: body.jobId };
  }

  async editGlobalCv(
    command: EditGlobalCvCommand,
  ): Promise<EditGlobalCvResponse> {
    const body = await this.putWithResult<
      EditGlobalCvApiDto,
      EditGlobalCvApiRequest
    >({
      url: cvsApiRoutes.myCv,
      command: CvsFactory.toEditApi(command),
    });
    return { version: body.version, updatedAt: body.updatedAt };
  }

  async deleteGlobalCv(): Promise<void> {
    await this.deleteWithResult({ url: cvsApiRoutes.myCv });
  }

  async requestCvImprovement(
    command: RequestCvImprovementCommand,
  ): Promise<RequestCvImprovementResponse> {
    const body = await this.postWithResult<
      RequestCvImprovementApiDto,
      RequestCvImprovementApiRequest
    >({
      url: cvsApiRoutes.improvements,
      command: CvsFactory.toImprovementApi(command),
      idempotencyKey: command.idempotencyKey,
    });
    return { jobId: body.jobId, credits: body.credits };
  }
}
