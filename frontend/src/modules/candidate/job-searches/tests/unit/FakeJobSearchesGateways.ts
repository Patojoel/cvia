import HttpException from "@/shared/exceptions/HttpException";

import type { CitiesReadGateway } from "../../gateway/read/CitiesReadGateway";
import type { JobSearchesReadGateway } from "../../gateway/read/JobSearchesReadGateway";
import type { JobSearchesWriteGateway } from "../../gateway/write/JobSearchesWriteGateway";
import type {
  JobSearch,
  JobSearchOptions,
  JobSearchSummary,
} from "../../models/JobSearch";
import type { OpenFoundOfferCommand } from "../../usecases/open-found-offer/OpenFoundOfferCommand";
import type { RequestJobSearchCommand } from "../../usecases/request-job-search/RequestJobSearchCommand";

const notFound = () =>
  new HttpException({
    status: 404,
    message: "Not Found",
    code: "JOB_SEARCH_NOT_FOUND",
  });

/** Fake écrit à la main : recherches réglables, compteurs d'appels. */
export class FakeJobSearchesReadGateway implements JobSearchesReadGateway {
  options: JobSearchOptions = {
    isOpen: true,
    prices: [
      { offers: 10, credits: 5 },
      { offers: 20, credits: 10 },
    ],
    hasCv: true,
    countryCode: "CM",
    jobs: ["Aide-comptable"],
    towns: ["Douala"],
  };
  searches = new Map<string, JobSearch>();
  summaries: JobSearchSummary[] = [];
  calls = { options: 0, search: 0, list: 0 };

  async getJobSearchOptions(): Promise<JobSearchOptions> {
    this.calls.options++;
    return this.options;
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
  /** La recherche de moins de 24 heures que l'API rouvrirait (R10). */
  reusedSearchId: string | null = null;
  refusal: HttpException | null = null;

  async requestJobSearch(command: RequestJobSearchCommand) {
    this.requests.push(command);
    if (this.refusal) throw this.refusal;
    return this.reusedSearchId
      ? { searchId: this.reusedSearchId, isReused: true, credits: 0 }
      : { searchId: command.searchId, isReused: false, credits: 5 };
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
