import type { components } from "@/shared/api/openapi";

import type { AiJob, AiJobKind, AiJobStatus } from "../../../models/AiJob";
import { cleanCvDocument, type CvDocument } from "../../../models/CvDocument";
import type { CvDraft, GlobalCv } from "../../../models/GlobalCv";
import {
  QUALITY_PARTS,
  SCORE_STATUSES,
  sectionOf,
  WEAKNESS_CODES,
  type GlobalCvScore,
} from "../../../models/scores";
import {
  IMPROVABLE_SECTIONS,
  type CvImprovement,
  type ImprovableSection,
} from "../../../models/cvImprovement";
import type { CvChoices, JobChoices } from "../../../models/CvChoices";
import type { CreateGlobalCvCommand } from "../../../usecases/create-global-cv/CreateGlobalCvCommand";
import type { RequestCvImprovementCommand } from "../../../usecases/request-cv-improvement/RequestCvImprovementCommand";
import type { EditGlobalCvCommand } from "../../../usecases/edit-global-cv/EditGlobalCvCommand";
import type { SaveCvDraftCommand } from "../../../usecases/save-cv-draft/SaveCvDraftCommand";

type Schemas = components["schemas"];
export type CvDocumentApiDto = Schemas["CvDocument"];
export type GlobalCvApiDto = Schemas["GlobalCvReadModel"];
export type GlobalCvScoreApiDto = Schemas["GlobalCvScoreReadModel"];
export type RequestGlobalCvScoreApiDto =
  Schemas["RequestGlobalCvScoreResponse"];
export type CvDraftApiDto = Schemas["CvDraftReadModel"];
export type CvImportApiDto = Schemas["CvImportReadModel"];
export type AiJobApiDto = Schemas["AiJobReadModel"];
export type SaveCvDraftApiRequest = Schemas["SaveCvDraftRequest"];
export type EditGlobalCvApiRequest = Schemas["EditGlobalCvRequest"];
export type EditGlobalCvApiDto = Schemas["EditGlobalCvResponse"];
export type CreateGlobalCvApiRequest = Schemas["CreateGlobalCvRequest"];
export type CvChoicesApiDto = Schemas["CvChoicesReadModel"];
export type JobChoicesApiRequest = Schemas["SuggestJobChoicesRequest"];
export type JobChoicesApiDto = Schemas["SuggestJobChoicesResponse"];
export type RewriteTextApiRequest = Schemas["RewriteTextRequest"];
export type RewriteTextApiDto = Schemas["RewriteTextResponse"];
export type TranscribeAudioApiDto = Schemas["TranscribeAudioResponse"];
export type AiJobStartedApiDto = Schemas["StartCvImportResponse"];
export type RequestCvImprovementApiRequest =
  Schemas["RequestCvImprovementRequest"];
export type RequestCvImprovementApiDto =
  Schemas["RequestCvImprovementResponse"];
export type CvImprovementApiDto = Schemas["CvImprovementReadModel"];

const KNOWN_STATUSES: readonly AiJobStatus[] = [
  "pending",
  "succeeded",
  "failed",
];
const KNOWN_KINDS: readonly AiJobKind[] = [
  "cv.import",
  "cv.compose",
  "cv.improve",
  "photo.retouch",
];

/** Toutes les conversions du module CV (CLAUDE.md : la Factory est le seul endroit). */
export const CvsFactory = {
  documentFromApi: (dto: CvDocumentApiDto): CvDocument => ({
    identity: { ...dto.identity },
    summary: dto.summary,
    experiences: dto.experiences.map((e) => ({
      ...e,
      missions: [...e.missions],
    })),
    educations: dto.educations.map((e) => ({ ...e })),
    skills: [...dto.skills],
    languages: dto.languages.map((l) => ({ ...l })),
    projects: dto.projects.map((p) => ({ ...p })),
    volunteering: dto.volunteering.map((v) => ({ ...v })),
    interests: [...dto.interests],
    referees: (dto.referees ?? []).map((r) => ({ ...r })),
    links: (dto.links ?? []).map((l) => ({ ...l })),
  }),

  toDocumentApi: (document: CvDocument): CvDocumentApiDto =>
    cleanCvDocument(document),

  globalCvFromApi: (dto: GlobalCvApiDto): GlobalCv => ({
    id: dto.id,
    document: CvsFactory.documentFromApi(dto.document),
    version: dto.version,
    updatedAt: dto.updatedAt,
  }),

  /** Un statut inconnu : « Score à venir », avec « Réessayer ». */
  globalCvScoreFromApi: (dto: GlobalCvScoreApiDto): GlobalCvScore => ({
    status: SCORE_STATUSES.find((status) => status === dto.status) ?? "failed",
    lastValue: dto.lastValue,
    value: dto.value,
    parts: dto.parts.map((part) => ({
      code: QUALITY_PARTS.find((code) => code === part.code) ?? "other",
      points: part.points,
      max: part.max,
    })),
    weaknesses: dto.weaknesses.map((weakness) => ({
      code: WEAKNESS_CODES.find((code) => code === weakness.code) ?? "other",
      section: sectionOf(weakness.section),
      text: weakness.text,
    })),
  }),

  draftFromApi: (dto: CvDraftApiDto): CvDraft => ({
    document: CvsFactory.documentFromApi(dto.document),
    step: dto.step,
    updatedAt: dto.updatedAt,
  }),

  aiJobFromApi: (dto: AiJobApiDto): AiJob => ({
    id: dto.id,
    kind: KNOWN_KINDS.find((k) => k === dto.kind) ?? "other",
    status: KNOWN_STATUSES.find((s) => s === dto.status) ?? "pending",
    errorCode: dto.errorCode ?? null,
  }),

  toSaveDraftApi: (command: SaveCvDraftCommand): SaveCvDraftApiRequest => ({
    document: CvsFactory.toDocumentApi(command.document),
    step: command.step,
  }),

  toCreateApi: (command: CreateGlobalCvCommand): CreateGlobalCvApiRequest => ({
    id: command.id,
    document: CvsFactory.toDocumentApi(command.document),
  }),

  jobChoicesFromApi: (dto: JobChoicesApiDto): JobChoices => ({
    tasks: [...dto.tasks],
    skills: [...dto.skills],
    degrees: [...dto.degrees],
  }),

  choicesFromApi: (dto: CvChoicesApiDto): CvChoices => ({
    occupations: dto.occupations.map((occupation) => ({
      title: occupation.title,
      feminineTitle: occupation.feminineTitle ?? null,
      tasks: [...occupation.tasks],
      skills: [...occupation.skills],
    })),
    cities: [...dto.cities],
    degrees: [...dto.degrees],
    languages: [...dto.languages],
  }),

  toEditApi: (command: EditGlobalCvCommand): EditGlobalCvApiRequest => ({
    document: CvsFactory.toDocumentApi(command.document),
    version: command.version,
  }),

  toImprovementApi: (
    command: RequestCvImprovementCommand,
  ): RequestCvImprovementApiRequest => ({
    sections: command.sections,
    tone: command.tone,
    instruction: command.instruction.trim(),
    language: command.language,
    tailoredCvId: command.tailoredCvId ?? null,
  }),

  /** Une section inconnue (nouvelle côté API) est ignorée. */
  improvementFromApi: (dto: CvImprovementApiDto): CvImprovement => ({
    id: dto.id,
    sections: dto.sections.filter((s): s is ImprovableSection =>
      IMPROVABLE_SECTIONS.some((known) => known === s),
    ),
    proposals: dto.proposals.map(CvsFactory.documentFromApi),
  }),
};
