import type { components } from "@/shared/api/openapi";

import {
  CONTRACT_TYPES,
  type ContractType,
  type JobOffer,
  type JobOfferMatch,
  type JobOfferSheet,
  type JobOfferSource,
  type JobOfferStatus,
} from "../../../models/JobOffer";
import { linesOf } from "../../../models/offerInput";
import type { CorrectJobOfferSheetCommand } from "../../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetCommand";
import type { CorrectJobOfferSheetResponse } from "../../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetResponse";

type Schemas = components["schemas"];
export type JobOfferApiDto = Schemas["JobOfferReadModel"];
export type JobOfferSheetApiDto = Schemas["JobOfferSheet"];
export type JobOfferMatchApiDto = Schemas["JobOfferMatchResult"];
export type SubmitJobOfferApiDto = Schemas["SubmitJobOfferResponse"];
export type SubmitJobOfferTextApiRequest = Schemas["SubmitJobOfferTextRequest"];
export type SubmitJobOfferLinkApiRequest = Schemas["SubmitJobOfferLinkRequest"];
export type CorrectJobOfferSheetApiRequest =
  Schemas["CorrectJobOfferSheetRequest"];
export type CorrectJobOfferSheetApiDto =
  Schemas["CorrectJobOfferSheetResponse"];

/** Les valeurs du formulaire de correction : une ligne par mission et par compétence. */
export interface OfferSheetFormValues {
  title: string;
  company: string;
  location: string;
  contractType: ContractType;
  missions: string;
  skills: string;
  education: string;
  experience: string;
  language: "fr" | "en";
  deadline: string;
}

const SOURCES: readonly JobOfferSource[] = ["text", "image", "link"];
const STATUSES: readonly JobOfferStatus[] = ["reading", "ready", "failed"];

/** Toutes les conversions du module ; une valeur inconnue de l'API devient une valeur sûre. */
export const OffersFactory = {
  fromApi(dto: JobOfferApiDto): JobOffer {
    return {
      id: dto.id,
      source: SOURCES.find((source) => source === dto.source) ?? "other",
      status: STATUSES.find((status) => status === dto.status) ?? "reading",
      errorCode: dto.errorCode,
      sheet: dto.sheet ? OffersFactory.sheetFromApi(dto.sheet) : null,
      version: dto.version,
      createdAt: dto.createdAt,
    };
  },

  sheetFromApi(dto: JobOfferSheetApiDto): JobOfferSheet {
    return {
      title: dto.title,
      company: dto.company,
      location: dto.location,
      contractType:
        CONTRACT_TYPES.find((type) => type === dto.contractType) ??
        (dto.contractType === "" ? "" : "other"),
      missions: [...dto.missions],
      skills: [...dto.skills],
      education: dto.education,
      experience: dto.experience,
      language: dto.language === "en" ? "en" : "fr",
      deadline: dto.deadline,
    };
  },

  matchFromApi(dto: JobOfferMatchApiDto): JobOfferMatch {
    return {
      score: dto.score,
      present: [...dto.present],
      missing: [...dto.missing],
    };
  },

  toCorrectApi(
    command: CorrectJobOfferSheetCommand,
  ): CorrectJobOfferSheetApiRequest {
    return { version: command.version, ...command.sheet };
  },

  correctedFromApi(
    dto: CorrectJobOfferSheetApiDto,
  ): CorrectJobOfferSheetResponse {
    return {
      offerId: dto.offerId,
      version: dto.version,
      sheet: OffersFactory.sheetFromApi(dto.sheet),
    };
  },

  toFormValues(sheet: JobOfferSheet): OfferSheetFormValues {
    return {
      title: sheet.title,
      company: sheet.company,
      location: sheet.location,
      contractType: sheet.contractType,
      missions: sheet.missions.join("\n"),
      skills: sheet.skills.join("\n"),
      education: sheet.education,
      experience: sheet.experience,
      language: sheet.language,
      deadline: sheet.deadline ?? "",
    };
  },

  toCorrectCommand(
    offer: Pick<JobOffer, "id" | "version">,
    values: OfferSheetFormValues,
  ): CorrectJobOfferSheetCommand {
    return {
      offerId: offer.id,
      version: offer.version,
      sheet: {
        title: values.title.trim(),
        company: values.company.trim(),
        location: values.location.trim(),
        contractType: values.contractType,
        missions: linesOf(values.missions),
        skills: linesOf(values.skills),
        education: values.education.trim(),
        experience: values.experience.trim(),
        language: values.language,
        deadline: values.deadline === "" ? null : values.deadline,
      },
    };
  },
};
