import type { AiJob } from "../../models/AiJob";
import type { CvChoices, JobChoices } from "../../models/CvChoices";
import type { CvDocument } from "../../models/CvDocument";
import type { CvImprovement } from "../../models/cvImprovement";
import type { CvDraft, GlobalCv } from "../../models/GlobalCv";
import type { GlobalCvScore } from "../../models/scores";

/** Port de lecture du module CV : `HttpCvsReadGateway`, ou un fake en test. */
export interface CvsReadGateway {
  /** UC-035 ; un compte sans CV global répond `notFound`. */
  getMyGlobalCv(signal?: AbortSignal): Promise<GlobalCv>;
  /** UC-095 : la note du CV global, ses parties et ce qui est à reprendre. */
  getMyGlobalCvScore(signal?: AbortSignal): Promise<GlobalCvScore>;
  /** UC-031 : jamais `notFound`, un parcours pas commencé est vide. */
  getMyCvDraft(signal?: AbortSignal): Promise<CvDraft>;
  /** UC-039 : les réponses proposées dans le pays du compte. */
  getMyCvChoices(
    language: "fr" | "en",
    signal?: AbortSignal,
  ): Promise<CvChoices>;
  /** UC-093 : gratuit ; demandé à l'assistant la première fois, puis gardé pour tous. */
  getJobChoices(
    title: string,
    language: "fr" | "en",
    signal?: AbortSignal,
  ): Promise<JobChoices>;
  /** UC-034 : ce que l'import a lu. */
  getMyCvImport(
    importId: string,
    signal?: AbortSignal,
  ): Promise<{ id: string; document: CvDocument }>;
  getMyAiJob(jobId: string, signal?: AbortSignal): Promise<AiJob>;
  /** UC-047 : les propositions, une fois la tâche réussie. */
  getMyCvImprovement(
    improvementId: string,
    signal?: AbortSignal,
  ): Promise<CvImprovement>;
}
