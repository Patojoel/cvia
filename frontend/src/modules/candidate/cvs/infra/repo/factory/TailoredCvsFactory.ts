import type { components } from "@/shared/api/openapi";

import {
  isLetterTone,
  type CoverLetter,
  type CoverLetterStatus,
} from "../../../models/CoverLetter";
import { versionReasonOf, type CvVersion } from "../../../models/CvVersion";
import type {
  TailoredCv,
  TailoredCvCard,
  TailoredCvStatus,
} from "../../../models/TailoredCv";
import { CvsFactory } from "./CvsFactory";

type Schemas = components["schemas"];
export type TailoredCvApiDto = Schemas["TailoredCvReadModel"];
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
export type RequestTailoredCvFromDraftApiRequest =
  Schemas["RequestTailoredCvFromDraftRequest"];
export type RequestTailoredCvFromDraftApiDto =
  Schemas["RequestTailoredCvFromDraftResponse"];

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
