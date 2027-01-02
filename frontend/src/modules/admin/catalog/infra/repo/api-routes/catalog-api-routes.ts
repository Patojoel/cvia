import type { SourcesFilter } from "../../../gateway/read/CatalogReadGateway";

const country = (code: string) =>
  `admin/job-catalog/countries/${encodeURIComponent(code)}`;

const source = (id: string) =>
  `admin/job-catalog/sources/${encodeURIComponent(id)}`;

export const CATALOG_API_ROUTES = {
  overview: "admin/job-catalog/overview",
  sources: ({ countryCode, step, page, size }: SourcesFilter) => {
    const query = new URLSearchParams({
      page: String(page),
      size: String(size),
    });
    if (step) query.set("step", step);
    return `${country(countryCode)}/sources?${query}`;
  },
  month: (month: string) =>
    `admin/job-catalog/months/${encodeURIComponent(month)}`,
  postings: (countryCode: string, text: string) =>
    `admin/job-catalog/postings?${new URLSearchParams({ countryCode, text })}`,
  removePosting: (id: string) =>
    `admin/job-catalog/postings/${encodeURIComponent(id)}/remove`,
  imports: (code: string) => `${country(code)}/imports`,
  source,
  access: (id: string) => `${source(id)}/access`,
  robotsCheck: (id: string) => `${source(id)}/robots-check`,
  terms: (id: string) => `${source(id)}/terms`,
  discard: (id: string) => `${source(id)}/discard`,
  reopen: (id: string) => `${source(id)}/reopen`,
  trials: (id: string) => `${source(id)}/trials`,
  activate: (id: string) => `${source(id)}/activate`,
  stop: (id: string) => `${source(id)}/stop`,
};
