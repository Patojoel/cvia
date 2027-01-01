import type {
  CatalogReadGateway,
  PostingsFilter,
  SourcesFilter,
} from "../../gateway/read/CatalogReadGateway";
import type { CatalogWriteGateway } from "../../gateway/write/CatalogWriteGateway";
import type { CatalogPosting } from "../../models/CatalogPosting";
import type {
  CatalogOverview,
  JobSource,
  SourceCounts,
  SourceHealth,
} from "../../models/JobCatalog";
import type { SearchMonth } from "../../models/SearchMonth";
import type { SourceControl, SourceRobots } from "../../models/SourceControl";
import type { SourceTrial } from "../../models/SourceTrial";
import type { ActivateSourceCommand } from "../../usecases/activate-source/ActivateSourceCommand";
import type { ChangeSourceAccessCommand } from "../../usecases/change-source-access/ChangeSourceAccessCommand";
import type { DiscardSourceCommand } from "../../usecases/discard-source/DiscardSourceCommand";
import type { ImportJobSourcesCommand } from "../../usecases/import-job-sources/ImportJobSourcesCommand";
import type { RemovePostingCommand } from "../../usecases/remove-posting/RemovePostingCommand";
import type { ReopenSourceCommand } from "../../usecases/reopen-source/ReopenSourceCommand";
import type { ReviewSourceTermsCommand } from "../../usecases/review-source-terms/ReviewSourceTermsCommand";
import type { StopSourceCommand } from "../../usecases/stop-source/StopSourceCommand";
import type { TrySourceCommand } from "../../usecases/try-source/TrySourceCommand";

export const NO_SOURCES: SourceCounts = {
  to_check: 0,
  active: 0,
  stopped: 0,
  broken: 0,
  discarded: 0,
};

export const NEVER_READ: SourceHealth = {
  openPostings: 0,
  lastReadOn: null,
  failedNights: 0,
  problem: null,
};

export const jobSource = (id: string, over: Partial<JobSource> = {}) => ({
  id,
  name: `Site ${id}`,
  category: "Site d'offres",
  siteUrl: `https://site-${id}.test/`,
  listUrl: null,
  step: "to_check" as const,
  stepSince: "2026-12-30T00:00:00Z",
  reason: null,
  ...NEVER_READ,
  ...over,
});

export const sourceControl = (
  over: Partial<SourceControl> = {},
): SourceControl => ({
  id: "1",
  version: 7,
  countryCode: "CM",
  name: "Site 1",
  category: "Site d'offres",
  siteUrl: "https://site-1.test/",
  access: {
    listUrl: "https://site-1.test/offres",
    mode: "html",
    platform: null,
    linkFilter: null,
    requestBody: null,
  },
  revision: 2,
  step: "to_check",
  stepSince: "2026-12-30T00:00:00Z",
  reason: null,
  ...NEVER_READ,
  robots: null,
  terms: null,
  missing: ["robots", "terms", "trial"],
  refusals: [],
  lastTrial: null,
  ...over,
});

export const sourceTrial = (over: Partial<SourceTrial> = {}): SourceTrial => ({
  revision: 2,
  requestedAt: "2026-12-31T09:00:00Z",
  state: "done",
  readCount: 3,
  costUsdMicros: 3600,
  linksFound: 24,
  problem: null,
  suggestedLinkFilter: null,
  postings: [],
  refused: [],
  ...over,
});

export const ROBOTS_ALLOWED: SourceRobots = {
  verdict: "allowed",
  delaySeconds: 5,
  checkedAt: "2026-12-31T09:00:00Z",
};

export class FakeCatalogReadGateway implements CatalogReadGateway {
  overview: CatalogOverview = {
    countries: [],
    apify: null,
    todo: [],
    lastNight: null,
  };
  postings: CatalogPosting[] = [];
  sources: JobSource[] = [];
  source: SourceControl = sourceControl();
  pageSize = 50;
  calls = {
    overview: 0,
    sources: [] as (SourcesFilter & { after: string | null })[],
    source: 0,
    months: [] as string[],
    postings: [] as PostingsFilter[],
  };

  async getOverview() {
    this.calls.overview += 1;
    return this.overview;
  }

  async listSources(filter: SourcesFilter & { after: string | null }) {
    this.calls.sources.push(filter);
    const kept = this.sources.filter(
      ({ step }) => filter.step === null || step === filter.step,
    );
    const from = kept.findIndex(({ id }) => id === filter.after) + 1;
    const sources = kept.slice(from, from + this.pageSize);
    return {
      sources,
      counts: { ...NO_SOURCES, to_check: this.sources.length },
      nextAfter:
        from + this.pageSize < kept.length
          ? (sources.at(-1)?.id ?? null)
          : null,
    };
  }

  async getSource() {
    this.calls.source += 1;
    return this.source;
  }

  async getMonth(month: string): Promise<SearchMonth> {
    this.calls.months.push(month);
    return {
      month,
      searches: {
        total: 0,
        ours: 0,
        oursThenElsewhere: 0,
        elsewhere: 0,
        empty: 0,
      },
      ai: [],
      apify: null,
      credits: { purchased: 0, offered: 0 },
      withoutResult: [],
    };
  }

  async searchPostings(filter: PostingsFilter) {
    this.calls.postings.push(filter);
    return this.postings;
  }
}

export class FakeCatalogWriteGateway implements CatalogWriteGateway {
  imports: ImportJobSourcesCommand[] = [];
  sent: object[] = [];
  failure: Error | null = null;

  async importSources(command: ImportJobSourcesCommand) {
    this.imports.push(command);
    if (this.failure) throw this.failure;
    return { added: 57, known: 1, withoutAddress: 1 };
  }

  changeAccess = (command: ChangeSourceAccessCommand) => this.record(command);
  reviewTerms = (command: ReviewSourceTermsCommand) => this.record(command);
  discard = (command: DiscardSourceCommand) => this.record(command);
  reopen = (command: ReopenSourceCommand) => this.record(command);
  trySource = (command: TrySourceCommand) => this.record(command);
  activate = (command: ActivateSourceCommand) => this.record(command);
  stop = (command: StopSourceCommand) => this.record(command);
  removePosting = (command: RemovePostingCommand) => this.record(command);

  async checkRobots() {
    if (this.failure) throw this.failure;
    return ROBOTS_ALLOWED;
  }

  private async record(command: object) {
    if (this.failure) throw this.failure;
    this.sent.push(command);
  }
}
