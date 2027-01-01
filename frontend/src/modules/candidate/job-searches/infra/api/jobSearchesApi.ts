import { api, gatewayQuery } from "@/app/store/api";

import type {
  JobSearchOptionsQuery,
  SearchCountQuery,
} from "../../gateway/read/JobSearchesReadGateway";
import type {
  JobSearch,
  JobSearchOptions,
  JobSearchSummary,
} from "../../models/JobSearch";
import type { SearchCount } from "../../models/SearchCount";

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
        // UC-121 R14 : ce qui reste à chercher aujourd'hui.
        { type: "JobSearches", id: "LIST" },
      ],
    }),
    countOffers: build.query<SearchCount, SearchCountQuery>({
      queryFn: gatewayQuery(({ candidate }, query, signal) =>
        candidate.jobSearches.jobSearchesReadGateway.countOffers(query, signal),
      ),
      // Des offres obtenues ne se comptent plus (R12).
      providesTags: [{ type: "JobSearches", id: "LIST" }],
      // Revenir au choix précédent ne recompte pas : 60 comptes par heure au plus.
      keepUnusedDataFor: 300,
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
  useCountOffersQuery,
  useGetJobSearchOptionsQuery,
  useGetMyJobSearchQuery,
  useListCitiesQuery,
  useListMyJobSearchesQuery,
} = jobSearchesApi;
