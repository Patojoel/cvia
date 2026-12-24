import type { components } from "@/shared/api/openapi";

import {
  isLetterTone,
  type CoverLetter,
  type CoverLetterStatus,
} from "../../../models/CoverLetter";
import { versionReasonOf, type CvVersion } from "../../../models/CvVersion";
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
import type {
  TailoredCv,
  TailoredCvCard,
  TailoredCvStatus,
} from "../../../models/TailoredCv";
import { CvsFactory } from "./CvsFactory";

type Schemas = components["schemas"];
export type TailoredCvApiDto = Schemas["TailoredCvReadModel"];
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

/** Les conversions des CV adaptés ; une valeur inconnue de l'API devient une valeur sûre. */
export const TailoredCvsFactory = {
  fromApi(dto: TailoredCvApiDto): TailoredCv {
    return {
      id: dto.id,
      offerId: dto.offerId,
      title: dto.title,
      status: statusOf(dto.status),
      errorCode: dto.errorCode,
      document: dto.document ? CvsFactory.documentFromApi(dto.document) : null,
      language: dto.language === "en" ? "en" : "fr",
      scoreBefore: dto.scoreBefore,
      scoreAfter: dto.scoreAfter,
      missing: [...dto.missing],
      steps: TAILORING_STEPS.filter((step) =>
        dto.progress?.steps.includes(step),
      ),
      original: dto.original ? CvsFactory.documentFromApi(dto.original) : null,
      changes: changesFromApi(dto.changes),
      version: dto.version,
      createdAt: dto.createdAt,
    };
  },

  cardFromApi(dto: TailoredCvCardApiDto): TailoredCvCard {
    return {
      id: dto.id,
      offerId: dto.offerId,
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
        foundIn: demand.foundIn
          ? (DEMAND_SOURCES.find((source) => source === demand.foundIn) ??
            "summary")
          : null,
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
