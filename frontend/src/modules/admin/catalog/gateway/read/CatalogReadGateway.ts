import type { Paging } from "@/shared/utils/pagination";

import type {
  CatalogOverview,
  JobSourcesPage,
  SourceStep,
} from "../../models/JobCatalog";
import type { CatalogPosting } from "../../models/CatalogPosting";
import type { SearchMonth } from "../../models/SearchMonth";
import type { SourceControl } from "../../models/SourceControl";

export interface SourcesFilter extends Paging {
  countryCode: string;
  step: SourceStep | null;
}

export interface PostingsFilter {
  countryCode: string;
  text: string;
}

export interface CatalogReadGateway {
  getOverview(signal?: AbortSignal): Promise<CatalogOverview>;
  listSources(
    filter: SourcesFilter,
    signal?: AbortSignal,
  ): Promise<JobSourcesPage>;
  getSource(sourceId: string, signal?: AbortSignal): Promise<SourceControl>;
  getMonth(month: string, signal?: AbortSignal): Promise<SearchMonth>;
  searchPostings(
    filter: PostingsFilter,
    signal?: AbortSignal,
  ): Promise<CatalogPosting[]>;
}
