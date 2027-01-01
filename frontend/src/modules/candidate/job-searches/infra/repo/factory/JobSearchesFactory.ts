import type { components } from "@/shared/api/openapi";

import type {
  JobSearchOptionsQuery,
  SearchCountQuery,
} from "../../../gateway/read/JobSearchesReadGateway";
import {
  httpsUrl,
  OFFER_LEVELS,
  TASK_STATES,
  type FoundOffer,
  type JobSearch,
  type JobSearchOptions,
  type JobSearchStatus,
  type JobSearchSummary,
  type SearchTaskState,
} from "../../../models/JobSearch";
import type { SearchCount } from "../../../models/SearchCount";
import type { OpenFoundOfferResponse } from "../../../usecases/open-found-offer/OpenFoundOfferResponse";
import type { RequestJobSearchCommand } from "../../../usecases/request-job-search/RequestJobSearchCommand";
import type { RequestJobSearchResponse } from "../../../usecases/request-job-search/RequestJobSearchResponse";

type Schemas = components["schemas"];
export type JobSearchOptionsApiDto = Schemas["JobSearchOptionsReadModel"];
export type JobSearchApiDto = Schemas["JobSearchReadModel"];
export type JobSearchSummaryApiDto = Schemas["JobSearchSummary"];
export type FoundOfferApiDto = Schemas["FoundOfferReadModel"];
export type JobSearchCountApiDto = Schemas["JobSearchCountReadModel"];
export type CountJobSearchApiRequest = Schemas["CountJobSearchRequest"];
export type RequestJobSearchApiRequest = Schemas["RequestJobSearchRequest"];
export type OpenFoundOfferApiDto = Schemas["SubmitJobOfferResponse"];

/** Un statut inconnu reste « en recherche » : on relit plutôt que d'annoncer un résultat. */
const statusFromApi = (status: string): JobSearchStatus =>
  status === "ready" || status === "failed" ? status : "searching";

/** Une étape inconnue ne promet rien et ne fait pas relire sans fin. */
const taskFromApi = (state: string): SearchTaskState =>
  TASK_STATES.find((known) => known === state) ?? "none";

/** L'API veut les deux dates ou aucune. */
const datesToApi = ({
  from,
  to,
}: Pick<SearchCountQuery, "from" | "to">): Pick<
  SearchCountQuery,
  "from" | "to"
> => (from && to ? { from, to } : { from: null, to: null });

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
      prices: dto.prices.map(({ offers, credits }) => ({ offers, credits })),
      hasCv: dto.hasCv,
      countryCode: dto.countryCode,
      jobs: [...dto.jobs],
      towns: [...dto.towns],
      readyCountries: [...dto.readyCountries],
      remainingSearches: dto.remainingSearches,
      remainingOffers: dto.remainingOffers,
      elsewhere: {
        isOpen: dto.elsewhere.isOpen,
        reopensOn: dto.elsewhere.reopensOn ?? null,
      },
    };
  },

  toCountApi(query: SearchCountQuery): CountJobSearchApiRequest {
    return {
      job: query.job.trim(),
      countryCode: query.countryCode,
      town: query.town.trim(),
      isRemote: query.isRemote,
      ...datesToApi(query),
    };
  },

  countFromApi(dto: JobSearchCountApiDto): SearchCount {
    return {
      isReady: dto.isReady,
      offers: dto.offers,
      residentsOnly: dto.residentsOnly,
      prices: dto.prices.map(({ offers, credits }) => ({ offers, credits })),
      elsewhere: {
        isOpen: dto.elsewhere.isOpen,
        reopensOn: dto.elsewhere.reopensOn ?? null,
        offers: dto.elsewhere.offers,
        maxCredits: dto.elsewhere.maxCredits,
      },
      wholeCountry: dto.wholeCountry,
      longerPeriod: dto.longerPeriod,
      previousSearchId: dto.previousSearchId ?? null,
    };
  },

  /** Le fichier des villes d'un pays : un tableau de noms, rien d'autre n'est gardé. */
  citiesFromApi(body: unknown): string[] {
    return Array.isArray(body)
      ? body.filter((name): name is string => typeof name === "string")
      : [];
  },

  offerFromApi(dto: FoundOfferApiDto): FoundOffer {
    return {
      id: dto.id,
      title: dto.title,
      company: dto.company,
      location: dto.location,
      isRemote: dto.isRemote,
      excerpt: dto.excerpt,
      isShort: dto.isShort,
      url: httpsUrl(dto.url),
      isResidentsOnly: dto.isResidentsOnly,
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
      isRemote: dto.isRemote,
      from: dto.from,
      to: dto.to,
      requestedOffers: dto.requestedOffers,
      price: dto.price,
      refundedCredits: dto.refundedCredits,
      tailoredCvId: dto.tailoredCvId,
      status: statusFromApi(dto.status),
      errorCode: dto.errorCode,
      requestedAt: dto.requestedAt,
      offers: dto.offers.map(JobSearchesFactory.offerFromApi),
      ranking: taskFromApi(dto.ranking),
      elsewhere: {
        state: taskFromApi(dto.elsewhere.state),
        isOpen: dto.elsewhere.isOpen,
        offers: dto.elsewhere.offers,
        maxCredits: dto.elsewhere.maxCredits,
        foundOffers: dto.elsewhere.foundOffers,
        credits: dto.elsewhere.credits,
        refundedCredits: dto.elsewhere.refundedCredits,
      },
    };
  },

  summaryFromApi(dto: JobSearchSummaryApiDto): JobSearchSummary {
    return {
      id: dto.id,
      job: dto.job,
      town: dto.town,
      countryCode: dto.countryCode,
      isRemote: dto.isRemote,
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
      countryCode: command.countryCode,
      town: command.town.trim(),
      offers: command.offers,
      isRemote: command.isRemote,
      ...datesToApi(command),
      language: command.language,
      tailoredCvId: command.tailoredCvId,
      isElsewhere: command.isElsewhere,
    };
  },

  /** Un autre id que celui demandé : une recherche déjà faite se rouvre. */
  requestedFromApi(
    dto: JobSearchApiDto,
    searchId: string,
  ): RequestJobSearchResponse {
    return {
      search: JobSearchesFactory.fromApi(dto),
      isReused: dto.id !== searchId,
    };
  },

  openedFromApi(dto: OpenFoundOfferApiDto): OpenFoundOfferResponse {
    return { offerId: dto.offerId };
  },
};
