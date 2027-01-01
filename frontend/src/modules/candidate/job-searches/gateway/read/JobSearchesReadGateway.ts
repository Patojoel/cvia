import type {
  JobSearch,
  JobSearchLanguage,
  JobSearchOptions,
  JobSearchSummary,
} from "../../models/JobSearch";
import type { SearchCount } from "../../models/SearchCount";

export interface JobSearchOptionsQuery {
  language: JobSearchLanguage;
  /** `null` : d'après le CV global. */
  tailoredCvId: string | null;
}

/** UC-121 R1 : ce que le candidat a choisi, sans son CV. */
export interface SearchCountQuery {
  job: string;
  /** Vide : partout dans le monde. */
  countryCode: string;
  /** Vide : tout le pays. */
  town: string;
  isRemote: boolean;
  from: string | null;
  to: string | null;
}

export interface JobSearchesReadGateway {
  getJobSearchOptions(
    query: JobSearchOptionsQuery,
    signal?: AbortSignal,
  ): Promise<JobSearchOptions>;
  /** Un `POST` côté API : le métier écrit ne passe dans aucune adresse. */
  countOffers(
    query: SearchCountQuery,
    signal?: AbortSignal,
  ): Promise<SearchCount>;
  getMyJobSearch(searchId: string, signal?: AbortSignal): Promise<JobSearch>;
  listMyJobSearches(signal?: AbortSignal): Promise<JobSearchSummary[]>;
}
