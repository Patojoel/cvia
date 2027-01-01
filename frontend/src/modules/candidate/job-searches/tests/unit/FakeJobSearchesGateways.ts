import HttpException from "@/shared/exceptions/HttpException";

import type { CitiesReadGateway } from "../../gateway/read/CitiesReadGateway";
import type {
  JobSearchesReadGateway,
  SearchCountQuery,
} from "../../gateway/read/JobSearchesReadGateway";
import type { JobSearchesWriteGateway } from "../../gateway/write/JobSearchesWriteGateway";
import type {
  JobSearch,
  JobSearchOptions,
  JobSearchSummary,
} from "../../models/JobSearch";
import type { SearchCount } from "../../models/SearchCount";
import type { OpenFoundOfferCommand } from "../../usecases/open-found-offer/OpenFoundOfferCommand";
import type { RankOffersCommand } from "../../usecases/rank-offers/RankOffersCommand";
import type { RequestJobSearchCommand } from "../../usecases/request-job-search/RequestJobSearchCommand";
import type { SearchElsewhereCommand } from "../../usecases/search-elsewhere/SearchElsewhereCommand";

const notFound = () =>
  new HttpException({
    status: 404,
    message: "Not Found",
    code: "JOB_SEARCH_NOT_FOUND",
  });

/** Rien ailleurs, ni demandé ni à proposer. */
export const NOWHERE_ELSE: JobSearch["elsewhere"] = {
  state: "none",
  isOpen: true,
  offers: 0,
  maxCredits: 0,
  foundOffers: 0,
  credits: 0,
  refundedCredits: 0,
};

/** 38 offres prêtes, comme dans la fiche UC-121. */
export const countOf = (overrides: Partial<SearchCount> = {}): SearchCount => ({
  isReady: true,
  offers: 38,
  residentsOnly: 0,
  prices: [
    { offers: 10, credits: 5 },
    { offers: 20, credits: 10 },
  ],
  elsewhere: { isOpen: true, reopensOn: null, offers: 0, maxCredits: 0 },
  wholeCountry: 0,
  longerPeriod: 0,
  previousSearchId: null,
  ...overrides,
});

/** Fake écrit à la main : recherches réglables, compteurs d'appels. */
export class FakeJobSearchesReadGateway implements JobSearchesReadGateway {
  options: JobSearchOptions = {
    prices: [
      { offers: 10, credits: 5 },
      { offers: 20, credits: 10 },
    ],
    hasCv: true,
    countryCode: "CM",
    jobs: ["Aide-comptable"],
    towns: ["Douala"],
    readyCountries: ["CM"],
    remainingSearches: 10,
    remainingOffers: 300,
    elsewhere: { isOpen: true, reopensOn: null },
  };
  count = countOf();
  counted: SearchCountQuery[] = [];
  searches = new Map<string, JobSearch>();
  summaries: JobSearchSummary[] = [];
  calls = { options: 0, search: 0, list: 0 };

  async getJobSearchOptions(): Promise<JobSearchOptions> {
    this.calls.options++;
    return this.options;
  }

  async countOffers(query: SearchCountQuery): Promise<SearchCount> {
    this.counted.push(query);
    return this.count;
  }

  async getMyJobSearch(searchId: string): Promise<JobSearch> {
    this.calls.search++;
    const search = this.searches.get(searchId);
    if (!search) throw notFound();
    return search;
  }

  async listMyJobSearches(): Promise<JobSearchSummary[]> {
    this.calls.list++;
    return this.summaries;
  }
}

export class FakeJobSearchesWriteGateway implements JobSearchesWriteGateway {
  requests: RequestJobSearchCommand[] = [];
  opened: OpenFoundOfferCommand[] = [];
  elsewhere: SearchElsewhereCommand[] = [];
  ranked: RankOffersCommand[] = [];
  /** La recherche de moins de 24 heures que l'API rouvrirait (R10). */
  reusedSearchId: string | null = null;
  refusal: HttpException | null = null;

  async requestJobSearch(command: RequestJobSearchCommand) {
    this.requests.push(command);
    if (this.refusal) throw this.refusal;
    const id = this.reusedSearchId ?? command.searchId;
    return {
      search: {
        id,
        job: command.job,
        town: command.town,
        countryCode: command.countryCode,
        isRemote: command.isRemote,
        from: command.from,
        to: command.to,
        requestedOffers: command.offers,
        price: 5,
        refundedCredits: 0,
        tailoredCvId: command.tailoredCvId,
        status: "ready" as const,
        errorCode: null,
        requestedAt: "2026-12-31T08:00:00Z",
        offers: [],
        ranking: "running" as const,
        elsewhere: NOWHERE_ELSE,
      },
      isReused: id !== command.searchId,
    };
  }

  async searchElsewhere(command: SearchElsewhereCommand): Promise<void> {
    this.elsewhere.push(command);
    if (this.refusal) throw this.refusal;
  }

  async rankOffers(command: RankOffersCommand): Promise<void> {
    this.ranked.push(command);
    if (this.refusal) throw this.refusal;
  }

  async openFoundOffer(command: OpenFoundOfferCommand) {
    this.opened.push(command);
    if (this.refusal) throw this.refusal;
    return { offerId: command.resultId };
  }
}

export class FakeCitiesReadGateway implements CitiesReadGateway {
  cities: Record<string, string[]> = { CM: ["Douala", "Yaoundé"] };
  calls: string[] = [];

  async listCities(countryCode: string): Promise<string[]> {
    this.calls.push(countryCode);
    return this.cities[countryCode] ?? [];
  }
}
