import HttpException from "@/shared/exceptions/HttpException";

import type { CvsReadGateway } from "../../gateway/read/CvsReadGateway";
import type { AiJob } from "../../models/AiJob";
import {
  NO_CHOICES,
  type CvChoices,
  type JobChoices,
} from "../../models/CvChoices";
import type { CvImprovement } from "../../models/cvImprovement";
import { emptyCvDocument, type CvDocument } from "../../models/CvDocument";
import type { CvDraft, GlobalCv } from "../../models/GlobalCv";
import type { GlobalCvScore } from "../../models/scores";

/** Fake écrit à la main : réponses réglables et compteurs d'appels. */
export class FakeCvsReadGateway implements CvsReadGateway {
  globalCv: GlobalCv | null = null;
  score: GlobalCvScore = {
    status: "ready",
    lastValue: 59,
    value: 59,
    parts: [],
    weaknesses: [],
  };
  draft: CvDraft = { document: emptyCvDocument(), step: "", updatedAt: null };
  imports = new Map<string, CvDocument>();
  jobs = new Map<string, AiJob>();
  improvements = new Map<string, CvImprovement>();
  choices: CvChoices = NO_CHOICES;
  choiceLanguages: string[] = [];
  jobChoices = new Map<string, JobChoices>();
  jobsAsked: string[] = [];
  calls = { globalCv: 0, draft: 0, job: 0, score: 0 };

  async getMyGlobalCv(): Promise<GlobalCv> {
    this.calls.globalCv++;
    if (!this.globalCv)
      throw new HttpException({
        status: 404,
        message: "Not Found",
        code: "GLOBAL_CV_NOT_FOUND",
      });
    return this.globalCv;
  }

  async getMyGlobalCvScore(): Promise<GlobalCvScore> {
    this.calls.score++;
    return this.score;
  }

  async getMyCvDraft(): Promise<CvDraft> {
    this.calls.draft++;
    return this.draft;
  }

  async getMyCvChoices(language: "fr" | "en"): Promise<CvChoices> {
    this.choiceLanguages.push(language);
    return this.choices;
  }

  async getJobChoices(title: string): Promise<JobChoices> {
    this.jobsAsked.push(title);
    return this.jobChoices.get(title) ?? { tasks: [], skills: [], degrees: [] };
  }

  async getMyCvImport(
    importId: string,
  ): Promise<{ id: string; document: CvDocument }> {
    const document = this.imports.get(importId);
    if (!document)
      throw new HttpException({
        status: 404,
        message: "Not Found",
        code: "CV_IMPORT_NOT_FOUND",
      });
    return { id: importId, document };
  }

  async getMyAiJob(jobId: string): Promise<AiJob> {
    this.calls.job++;
    const job = this.jobs.get(jobId);
    if (!job)
      throw new HttpException({
        status: 404,
        message: "Not Found",
        code: "AI_JOB_NOT_FOUND",
      });
    return job;
  }

  async getMyCvImprovement(improvementId: string): Promise<CvImprovement> {
    const improvement = this.improvements.get(improvementId);
    if (!improvement)
      throw new HttpException({
        status: 404,
        message: "Not Found",
        code: "CV_IMPROVEMENT_NOT_FOUND",
      });
    return improvement;
  }
}
