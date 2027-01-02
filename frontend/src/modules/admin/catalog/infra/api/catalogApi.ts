import { api, gatewayQuery } from "@/app/store/api";

import type {
  PostingsFilter,
  SourcesFilter,
} from "../../gateway/read/CatalogReadGateway";
import type { CatalogPosting } from "../../models/CatalogPosting";
import type { CatalogOverview, JobSourcesPage } from "../../models/JobCatalog";
import type { SearchMonth } from "../../models/SearchMonth";
import type { SourceControl } from "../../models/SourceControl";

export const adminCatalogApi = api.injectEndpoints({
  endpoints: (build) => ({
    getCatalogOverview: build.query<CatalogOverview, void>({
      queryFn: gatewayQuery(({ admin }, _arg, signal) =>
        admin.catalog.catalogReadGateway.getOverview(signal),
      ),
      providesTags: [{ type: "AdminJobCatalog", id: "OVERVIEW" }],
    }),
    listJobSources: build.query<JobSourcesPage, SourcesFilter>({
      queryFn: gatewayQuery(({ admin }, filter, signal) =>
        admin.catalog.catalogReadGateway.listSources(filter, signal),
      ),
      providesTags: [{ type: "AdminJobCatalog", id: "SOURCES" }],
    }),
    getJobSource: build.query<SourceControl, string>({
      queryFn: gatewayQuery(({ admin }, sourceId, signal) =>
        admin.catalog.catalogReadGateway.getSource(sourceId, signal),
      ),
      providesTags: [{ type: "AdminJobCatalog", id: "SOURCE" }],
    }),
    getSearchMonth: build.query<SearchMonth, string>({
      queryFn: gatewayQuery(({ admin }, month, signal) =>
        admin.catalog.catalogReadGateway.getMonth(month, signal),
      ),
      providesTags: [{ type: "AdminJobCatalog", id: "MONTH" }],
    }),
    searchCatalogPostings: build.query<CatalogPosting[], PostingsFilter>({
      queryFn: gatewayQuery(({ admin }, filter, signal) =>
        admin.catalog.catalogReadGateway.searchPostings(filter, signal),
      ),
      providesTags: [{ type: "AdminJobCatalog", id: "POSTINGS" }],
    }),
  }),
});

export const {
  useGetCatalogOverviewQuery,
  useListJobSourcesQuery,
  useGetJobSourceQuery,
  useGetSearchMonthQuery,
  useSearchCatalogPostingsQuery,
} = adminCatalogApi;
