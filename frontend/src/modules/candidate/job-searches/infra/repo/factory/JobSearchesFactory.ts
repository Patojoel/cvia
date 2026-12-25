import type { components } from "@/shared/api/openapi";

import type { JobSearchOptionsQuery } from "../../../gateway/read/JobSearchesReadGateway";
import {
  httpsUrl,
  OFFER_LEVELS,
  type FoundOffer,
  type JobSearch,
  type JobSearchOptions,
  type JobSearchStatus,
  type JobSearchSummary,
} from "../../../models/JobSearch";
import type { OpenFoundOfferResponse } from "../../../usecases/open-found-offer/OpenFoundOfferResponse";
import type { RequestJobSearchCommand } from "../../../usecases/request-job-search/RequestJobSearchCommand";
import type { RequestJobSearchResponse } from "../../../usecases/request-job-search/RequestJobSearchResponse";

type Schemas = components["schemas"];
export type JobSearchOptionsApiDto = Schemas["JobSearchOptionsReadModel"];
export type JobSearchApiDto = Schemas["JobSearchReadModel"];
export type JobSearchSummaryApiDto = Schemas["JobSearchSummary"];
export type FoundOfferApiDto = Schemas["FoundOfferReadModel"];
export type RequestJobSearchApiRequest = Schemas["RequestJobSearchRequest"];
export type RequestJobSearchApiDto = Schemas["RequestJobSearchResponse"];
export type OpenFoundOfferApiDto = Schemas["SubmitJobOfferResponse"];

/** Un statut inconnu reste « en recherche » : on relit plutôt que d'annoncer un résultat. */
const statusFromApi = (status: string): JobSearchStatus =>
  status === "ready" || status === "failed" ? status : "searching";

/** Toutes les conversions du module. */
export const JobSearchesFactory = {
  toOptionsQuery({ language, tailoredCvId }: JobSearchOptionsQuery): string {
    return new URLSearchParams({
      language,
      ...(tailoredCvId ? { tailoredCvId } : {}),
    }).toString();
  },

  optionsFromApi(dto: JobSearchOptionsApiDto): JobSearchOptions {
    return {
      isOpen: dto.isOpen,
      credits: dto.credits,
      hasCv: dto.hasCv,
      countryCode: dto.countryCode,
      jobs: [...dto.jobs],
      towns: [...dto.towns],
    };
  },

  offerFromApi(dto: FoundOfferApiDto): FoundOffer {
    return {
      id: dto.id,
      title: dto.title,
      company: dto.company,
      location: dto.location,
      excerpt: dto.excerpt,
      isShort: dto.isShort,
      url: httpsUrl(dto.url),
      source: dto.source,
      postedOn: dto.postedOn,
      level: OFFER_LEVELS.find((level) => level === dto.level) ?? null,
      reason: dto.reason,
      isOpened: dto.isOpened,
    };
  },

  fromApi(dto: JobSearchApiDto): JobSearch {
    return {
      id: dto.id,
      job: dto.job,
      town: dto.town,
      countryCode: dto.countryCode,
      tailoredCvId: dto.tailoredCvId,
      status: statusFromApi(dto.status),
      errorCode: dto.errorCode,
      requestedAt: dto.requestedAt,
      offers: dto.offers.map(JobSearchesFactory.offerFromApi),
    };
  },

  summaryFromApi(dto: JobSearchSummaryApiDto): JobSearchSummary {
    return {
      id: dto.id,
      job: dto.job,
      town: dto.town,
      status: statusFromApi(dto.status),
      errorCode: dto.errorCode,
      offerCount: dto.offerCount,
      requestedAt: dto.requestedAt,
    };
  },

  toRequestApi(command: RequestJobSearchCommand): RequestJobSearchApiRequest {
    return {
      id: command.searchId,
      job: command.job.trim(),
      town: command.town.trim(),
      language: command.language,
      tailoredCvId: command.tailoredCvId,
    };
  },

  requestedFromApi(dto: RequestJobSearchApiDto): RequestJobSearchResponse {
    return {
      searchId: dto.searchId,
      isReused: dto.isReused,
      credits: dto.credits,
    };
  },

  openedFromApi(dto: OpenFoundOfferApiDto): OpenFoundOfferResponse {
    return { offerId: dto.offerId };
  },
};
