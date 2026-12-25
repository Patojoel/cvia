import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { CvsReadGateway } from "../../../gateway/read/CvsReadGateway";
import type { AiJob } from "../../../models/AiJob";
import type { CvChoices, JobChoices } from "../../../models/CvChoices";
import type { CvDocument } from "../../../models/CvDocument";
import type { CvImprovement } from "../../../models/cvImprovement";
import type { CvDraft, GlobalCv } from "../../../models/GlobalCv";
import type { GlobalCvScore } from "../../../models/scores";
import { cvsApiRoutes } from "../api-routes/cvs-api-routes";
import {
  CvsFactory,
  type AiJobApiDto,
  type CvChoicesApiDto,
  type CvDraftApiDto,
  type CvImportApiDto,
  type CvImprovementApiDto,
  type GlobalCvApiDto,
  type GlobalCvScoreApiDto,
  type JobChoicesApiDto,
  type JobChoicesApiRequest,
} from "../factory/CvsFactory";

export class HttpCvsReadGateway extends HttpProvider implements CvsReadGateway {
  async getMyGlobalCv(signal?: AbortSignal): Promise<GlobalCv> {
    const body = await this.getWithResult<GlobalCvApiDto>({
      url: cvsApiRoutes.myCv,
      signal,
    });
    return CvsFactory.globalCvFromApi(body);
  }

  async getMyGlobalCvScore(signal?: AbortSignal): Promise<GlobalCvScore> {
    const body = await this.getWithResult<GlobalCvScoreApiDto>({
      url: cvsApiRoutes.myCvScore,
      signal,
    });
    return CvsFactory.globalCvScoreFromApi(body);
  }

  async getMyCvDraft(signal?: AbortSignal): Promise<CvDraft> {
    const body = await this.getWithResult<CvDraftApiDto>({
      url: cvsApiRoutes.myCvDraft,
      signal,
    });
    return CvsFactory.draftFromApi(body);
  }

  async getMyCvChoices(
    language: "fr" | "en",
    signal?: AbortSignal,
  ): Promise<CvChoices> {
    const body = await this.getWithResult<CvChoicesApiDto>({
      url: cvsApiRoutes.myCvChoices(language),
      signal,
    });
    return CvsFactory.choicesFromApi(body);
  }

  // Un POST : le métier est un texte libre, il n'a pas sa place dans une adresse.
  async getJobChoices(
    title: string,
    language: "fr" | "en",
    signal?: AbortSignal,
  ): Promise<JobChoices> {
    const body = await this.postWithResult<
      JobChoicesApiDto,
      JobChoicesApiRequest
    >({ url: cvsApiRoutes.jobChoices, command: { title, language }, signal });
    return CvsFactory.jobChoicesFromApi(body);
  }

  async getMyCvImport(
    importId: string,
    signal?: AbortSignal,
  ): Promise<{ id: string; document: CvDocument }> {
    const body = await this.getWithResult<CvImportApiDto>({
      url: cvsApiRoutes.myImport(importId),
      signal,
    });
    return { id: body.id, document: CvsFactory.documentFromApi(body.document) };
  }

  async getMyAiJob(jobId: string, signal?: AbortSignal): Promise<AiJob> {
    const body = await this.getWithResult<AiJobApiDto>({
      url: cvsApiRoutes.myAiJob(jobId),
      signal,
    });
    return CvsFactory.aiJobFromApi(body);
  }

  async getMyCvImprovement(
    improvementId: string,
    signal?: AbortSignal,
  ): Promise<CvImprovement> {
    const body = await this.getWithResult<CvImprovementApiDto>({
      url: cvsApiRoutes.myImprovement(improvementId),
      signal,
    });
    return CvsFactory.improvementFromApi(body);
  }
}
