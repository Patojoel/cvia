import type { components } from "@/shared/api/openapi";

import {
  isLetterTone,
  type CoverLetter,
  type CoverLetterStatus,
} from "../../../models/CoverLetter";
import { versionReasonOf, type CvVersion } from "../../../models/CvVersion";
import { askedLinksOf } from "../../../models/cvLinks";
import {
  ANSWER_LEVELS,
  DEMAND_SOURCES,
  type AnswerLevel,
  type OfferComparison,
  type OfferComparisonStatus,
} from "../../../models/OfferComparison";
import {
  TAILORING_SECTIONS,
  TAILORING_STEPS,
  type TailoringChange,
} from "../../../models/Tailoring";
import {
  DEMAND_LEVELS,
  SCORE_STATUSES,
  type OfferScore,
  type TailoredCvScore,
} from "../../../models/scores";
import type {
  TailoredCv,
  TailoredCvCard,
  TailoredCvStatus,
} from "../../../models/TailoredCv";
import { CvsFactory } from "./CvsFactory";

type Schemas = components["schemas"];
export type TailoredCvApiDto = Schemas["TailoredCvReadModel"];
export type TailoredCvScoreApiDto = Schemas["TailoredCvScoreReadModel"];
export type RequestTailoredCvScoreApiDto =
  Schemas["RequestTailoredCvScoreResponse"];
export type OfferScoreApiDto = Schemas["OfferScoreReadModel"];
export type OfferComparisonApiDto = Schemas["OfferComparisonReadModel"];
export type RequestOfferComparisonApiRequest =
  Schemas["RequestOfferComparisonRequest"];
export type RequestOfferComparisonApiDto =
  Schemas["RequestOfferComparisonResponse"];
export type AnswerOfferQuestionsApiRequest =
  Schemas["AnswerOfferQuestionsRequest"];
export type AnswerOfferQuestionsApiDto =
  Schemas["AnswerOfferQuestionsResponse"];
export type TailoredCvCardApiDto = Schemas["TailoredCvSummary"];
export type RequestTailoredCvApiRequest = Schemas["RequestTailoredCvRequest"];
export type RequestTailoredCvApiDto = Schemas["RequestTailoredCvResponse"];
export type RequestCvTranslationApiRequest =
  Schemas["RequestCvTranslationRequest"];
export type RequestCvTranslationApiDto =
  Schemas["RequestCvTranslationResponse"];
export type RenameTailoredCvApiRequest = Schemas["RenameTailoredCvRequest"];
export type RenameTailoredCvApiDto = Schemas["RenameTailoredCvResponse"];
export type DuplicateTailoredCvApiRequest =
  Schemas["DuplicateTailoredCvRequest"];
export type CoverLetterApiDto = Schemas["CoverLetterReadModel"];
export type CvVersionApiDto = Schemas["CvVersionSummary"];
export type RequestCoverLetterApiRequest = Schemas["RequestCoverLetterRequest"];
export type RequestCoverLetterApiDto = Schemas["RequestCoverLetterResponse"];
export type EditCoverLetterApiRequest = Schemas["EditCoverLetterRequest"];
export type EditCoverLetterApiDto = Schemas["EditCoverLetterResponse"];
export type EditTailoredCvApiRequest = Schemas["EditTailoredCvRequest"];
export type EditTailoredCvApiDto = Schemas["EditTailoredCvResponse"];
export type UpdateTailoredCvsApiRequest = Schemas["UpdateTailoredCvsRequest"];
export type UpdateTailoredCvsApiDto = Schemas["UpdateTailoredCvsResponse"];

const STATUSES: readonly TailoredCvStatus[] = ["generating", "ready", "failed"];
const statusOf = (value: string): TailoredCvStatus =>
  STATUSES.find((status) => status === value) ?? "generating";

const LETTER_STATUSES: readonly CoverLetterStatus[] = [
  "writing",
  "ready",
  "failed",
];
const letterStatusOf = (value: string): CoverLetterStatus =>
  LETTER_STATUSES.find((status) => status === value) ?? "writing";

const COMPARISON_STATUSES: readonly OfferComparisonStatus[] = [
  "none",
  "comparing",
  "ready",
  "outdated",
  "failed",
];
const levelOf = (value: string | null | undefined): AnswerLevel | null =>
  ANSWER_LEVELS.find((level) => level === value) ?? null;

/** Un changement d'une partie inconnue de ce front est ignoré. */
const changesFromApi = (
  changes: Schemas["TailoringChange"][] | null | undefined,
): TailoringChange[] =>
  (changes ?? []).flatMap((change) => {
    const section = TAILORING_SECTIONS.find((name) => name === change.section);
    return section
      ? [
          {
            section,
            entry: change.entry,
            before: [...change.before],
            after: [...change.after],
            demand: change.demand ?? null,
            answer: levelOf(change.answer),
          },
        ]
      : [];
  });

const sourceOf = (value: string) =>
  value
    ? (DEMAND_SOURCES.find((source) => source === value) ?? "summary")
    : null;

const scoreFromApi = (dto: OfferScoreApiDto): OfferScore => ({
  value: dto.value,
  parts: dto.parts.flatMap((part) =>
    part.code === "demands" ||
    part.code === "experience" ||
    part.code === "diploma"
      ? [{ code: part.code, points: part.points, max: part.max }]
      : [],
  ),
  demands: dto.demands.map((demand) => ({
    label: demand.label,
    isEssential: demand.isEssential ?? false,
    level: DEMAND_LEVELS.find((level) => level === demand.level) ?? "absent",
    proof: demand.proof ?? "",
    foundIn: sourceOf(demand.foundIn),
  })),
  experience: dto.experience
    ? {
        askedYears: dto.experience.askedYears,
        months: dto.experience.months,
      }
    : null,
  diploma: dto.diploma
    ? {
        askedLevel: dto.diploma.askedLevel,
        askedField: dto.diploma.askedField,
        proof: dto.diploma.proof,
      }
    : null,
});

/** Les conversions des CV adaptés ; une valeur inconnue de l'API devient une valeur sûre. */
export const TailoredCvsFactory = {
  fromApi(dto: TailoredCvApiDto): TailoredCv {
    return {
      id: dto.id,
      offerId: dto.offerId,
      isTranslation: dto.isTranslation === true,
      title: dto.title,
      status: statusOf(dto.status),
      errorCode: dto.errorCode,
      document: dto.document ? CvsFactory.documentFromApi(dto.document) : null,
      language: dto.language === "en" ? "en" : "fr",
      steps: TAILORING_STEPS.filter((step) =>
        dto.progress?.steps.includes(step),
      ),
      original: dto.original ? CvsFactory.documentFromApi(dto.original) : null,
      changes: changesFromApi(dto.changes),
      askedLinks: askedLinksOf(dto.askedLinks),
      version: dto.version,
      createdAt: dto.createdAt,
    };
  },

  cardFromApi(dto: TailoredCvCardApiDto): TailoredCvCard {
    return {
      id: dto.id,
      offerId: dto.offerId,
      language:
        dto.language === "en" || dto.language === "fr" ? dto.language : null,
      isTranslation: dto.isTranslation,
      title: dto.title,
      status: statusOf(dto.status),
      scoreAfter: dto.scoreAfter,
      createdAt: dto.createdAt,
    };
  },

  comparisonFromApi(dto: OfferComparisonApiDto): OfferComparison {
    return {
      // Un statut inconnu : l'écran revient au score par mots.
      status:
        COMPARISON_STATUSES.find((status) => status === dto.status) ?? "failed",
      demands: dto.demands.map((demand) => ({
        label: demand.label,
        foundIn: sourceOf(demand.foundIn),
        foundAt: demand.foundAt,
        question: demand.question,
        statement: demand.statement,
        helpStatement: demand.helpStatement,
      })),
      answers: dto.answers.flatMap(({ demand, level, place }) => {
        const known = levelOf(level);
        return known ? [{ demand, level: known, place }] : [];
      }),
      places: [...dto.places],
      isFar: dto.isFar,
      score: dto.score ? scoreFromApi(dto.score) : null,
    };
  },

  scoreFromApi(dto: TailoredCvScoreApiDto): TailoredCvScore {
    return {
      status:
        SCORE_STATUSES.find((status) => status === dto.status) ?? "failed",
      lastValue: dto.lastValue,
      before: dto.before ? scoreFromApi(dto.before) : null,
      after: dto.after ? scoreFromApi(dto.after) : null,
    };
  },

  letterFromApi(dto: CoverLetterApiDto): CoverLetter {
    return {
      tailoredCvId: dto.tailoredCvId,
      status: letterStatusOf(dto.status),
      errorCode: dto.errorCode,
      tone: isLetterTone(dto.tone) ? dto.tone : "formal",
      language: dto.language === "en" ? "en" : "fr",
      body: dto.body,
      version: dto.version,
      updatedAt: dto.updatedAt,
    };
  },

  versionFromApi(dto: CvVersionApiDto): CvVersion {
    return {
      id: dto.id,
      reason: versionReasonOf(dto.reason),
      tone: dto.tone,
      createdAt: dto.createdAt,
    };
  },
};
