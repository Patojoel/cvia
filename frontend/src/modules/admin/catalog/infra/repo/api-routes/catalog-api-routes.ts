import type { SourceStep } from "../../../models/JobCatalog";

const country = (code: string) =>
  `admin/job-catalog/countries/${encodeURIComponent(code)}`;

const source = (id: string) =>
  `admin/job-catalog/sources/${encodeURIComponent(id)}`;

export const CATALOG_API_ROUTES = {
  overview: "admin/job-catalog/overview",
  sources: (code: string, step: SourceStep | null, after: string | null) => {
    const query = new URLSearchParams();
    if (step) query.set("step", step);
    if (after) query.set("after", after);
    return `${country(code)}/sources${query.size ? `?${query}` : ""}`;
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
