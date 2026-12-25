import { api, gatewayQuery } from "@/app/store/api";

import type { AiJob } from "../../models/AiJob";
import type { CvChoices, JobChoices } from "../../models/CvChoices";
import type { CvDocument } from "../../models/CvDocument";
import type { CvImprovement } from "../../models/cvImprovement";
import type { CvDraft, GlobalCv } from "../../models/GlobalCv";
import type { GlobalCvScore } from "../../models/scores";

export const cvsApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyGlobalCv: build.query<GlobalCv, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.cvs.cvsReadGateway.getMyGlobalCv(signal),
      ),
      providesTags: [{ type: "GlobalCv", id: "MINE" }],
    }),
    // UC-095 R14 : un CV enregistré relit sa note.
    getMyGlobalCvScore: build.query<GlobalCvScore, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.cvs.cvsReadGateway.getMyGlobalCvScore(signal),
      ),
      providesTags: [
        { type: "CvScores", id: "GLOBAL" },
        { type: "GlobalCv", id: "MINE" },
      ],
    }),
    getMyCvDraft: build.query<CvDraft, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.cvs.cvsReadGateway.getMyCvDraft(signal),
      ),
      providesTags: [{ type: "CvDraft", id: "MINE" }],
    }),
    // UC-039 : des données de référence, gardées une heure.
    getMyCvChoices: build.query<CvChoices, "fr" | "en">({
      queryFn: gatewayQuery(({ candidate }, language, signal) =>
        candidate.cvs.cvsReadGateway.getMyCvChoices(language, signal),
      ),
      keepUnusedDataFor: 3600,
    }),
    // UC-093 : un métier ne se redemande pas pendant la création.
    getJobChoices: build.query<
      JobChoices,
      { title: string; language: "fr" | "en" }
    >({
      queryFn: gatewayQuery(({ candidate }, { title, language }, signal) =>
        candidate.cvs.cvsReadGateway.getJobChoices(title, language, signal),
      ),
      keepUnusedDataFor: 3600,
    }),
    getMyCvImport: build.query<{ id: string; document: CvDocument }, string>({
      queryFn: gatewayQuery(({ candidate }, importId, signal) =>
        candidate.cvs.cvsReadGateway.getMyCvImport(importId, signal),
      ),
      providesTags: (_result, _error, importId) => [
        { type: "CvImports", id: importId },
      ],
    }),
    getMyAiJob: build.query<AiJob, string>({
      queryFn: gatewayQuery(({ candidate }, jobId, signal) =>
        candidate.cvs.cvsReadGateway.getMyAiJob(jobId, signal),
      ),
      providesTags: (_result, _error, jobId) => [{ type: "AiJobs", id: jobId }],
    }),
    // UC-047 : une amélioration ne change plus une fois écrite.
    getMyCvImprovement: build.query<CvImprovement, string>({
      queryFn: gatewayQuery(({ candidate }, improvementId, signal) =>
        candidate.cvs.cvsReadGateway.getMyCvImprovement(improvementId, signal),
      ),
    }),
  }),
});

export const {
  useGetMyGlobalCvQuery,
  useGetMyGlobalCvScoreQuery,
  useGetMyCvDraftQuery,
  useGetMyCvChoicesQuery,
  useGetMyCvImportQuery,
  useGetMyAiJobQuery,
  useGetMyCvImprovementQuery,
} = cvsApi;
