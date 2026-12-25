import type {
  JobSearch,
  JobSearchLanguage,
  JobSearchOptions,
  JobSearchSummary,
} from "../../models/JobSearch";

export interface JobSearchOptionsQuery {
  language: JobSearchLanguage;
  /** `null` : d'après le CV global. */
  tailoredCvId: string | null;
}

export interface JobSearchesReadGateway {
  getJobSearchOptions(
    query: JobSearchOptionsQuery,
    signal?: AbortSignal,
  ): Promise<JobSearchOptions>;
  getMyJobSearch(searchId: string, signal?: AbortSignal): Promise<JobSearch>;
  listMyJobSearches(signal?: AbortSignal): Promise<JobSearchSummary[]>;
}
