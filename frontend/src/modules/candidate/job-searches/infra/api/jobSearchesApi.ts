import { api, gatewayQuery } from "@/app/store/api";

import type { JobSearchOptionsQuery } from "../../gateway/read/JobSearchesReadGateway";
import type {
  JobSearch,
  JobSearchOptions,
  JobSearchSummary,
} from "../../models/JobSearch";

export const jobSearchesApi = api.injectEndpoints({
  endpoints: (build) => ({
    getJobSearchOptions: build.query<JobSearchOptions, JobSearchOptionsQuery>({
      queryFn: gatewayQuery(({ candidate }, query, signal) =>
        candidate.jobSearches.jobSearchesReadGateway.getJobSearchOptions(
          query,
          signal,
        ),
      ),
      // Les métiers et les villes viennent du CV.
      providesTags: [
        { type: "GlobalCv", id: "MINE" },
        { type: "TailoredCvs", id: "LIST" },
      ],
    }),
    listCities: build.query<string[], string>({
      queryFn: gatewayQuery(({ candidate }, countryCode, signal) =>
        candidate.jobSearches.citiesReadGateway.listCities(countryCode, signal),
      ),
      // Des données de référence : inutile de les relire.
      keepUnusedDataFor: 3600,
    }),
    getMyJobSearch: build.query<JobSearch, string>({
      queryFn: gatewayQuery(({ candidate }, searchId, signal) =>
        candidate.jobSearches.jobSearchesReadGateway.getMyJobSearch(
          searchId,
          signal,
        ),
      ),
      providesTags: (_result, _error, searchId) => [
        { type: "JobSearches", id: searchId },
      ],
    }),
    listMyJobSearches: build.query<JobSearchSummary[], void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.jobSearches.jobSearchesReadGateway.listMyJobSearches(signal),
      ),
      providesTags: [{ type: "JobSearches", id: "LIST" }],
    }),
  }),
});

export const {
  useGetJobSearchOptionsQuery,
  useGetMyJobSearchQuery,
  useListCitiesQuery,
  useListMyJobSearchesQuery,
} = jobSearchesApi;
