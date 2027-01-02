import type { components } from "@/shared/api/openapi";

import {
  toSourceStep,
  type CatalogOverview,
  type JobSourcesPage,
  type SourceCounts,
  type SourceHealth,
} from "../../../models/JobCatalog";
import type { CatalogPosting } from "../../../models/CatalogPosting";
import { TODO_KINDS, type NightReport } from "../../../models/NightReport";
import { AI_USAGES, type SearchMonth } from "../../../models/SearchMonth";
import {
  MISSING_CHECKS,
  READING_MODES,
  READING_REFUSALS,
  ROBOTS_VERDICTS,
  TERMS_VERDICTS,
  type SourceControl,
  type SourceRobots,
} from "../../../models/SourceControl";
import {
  CONTRACTS,
  READING_PROBLEMS,
  TRIAL_STATES,
  type ReadingProblem,
  type SourceTrial,
} from "../../../models/SourceTrial";
import type { ImportJobSourcesCommand } from "../../../usecases/import-job-sources/ImportJobSourcesCommand";

type Schemas = components["schemas"];
export type CatalogOverviewApiDto = Schemas["JobCatalogOverviewReadModel"];
export type JobSourcesApiDto = Schemas["JobSourcesReadModel"];
export type ImportJobSourcesApiDto = Schemas["ImportJobSourcesResponse"];
export type SourceControlApiDto = Schemas["JobSourceDetailReadModel"];
export type SourceTrialApiDto = Schemas["JobSourceTrialReadModel"];
export type SourceRobotsApiDto = Schemas["SaveJobSourceRobotsResponse"];
export type SearchMonthApiDto = Schemas["JobSearchMonthReadModel"];
export type CatalogPostingsApiDto = Schemas["CatalogPostingsReadModel"];
type NightApiDto = NonNullable<CatalogOverviewApiDto["lastNight"]>;

const oneOf = <T extends string>(
  values: readonly T[],
  value: string | null | undefined,
): T | null => values.find((known) => known === value) ?? null;
const known = <T extends string>(
  values: readonly T[],
  found: readonly string[],
): T[] => values.filter((value) => found.includes(value));

const toProblem = (code: string | null): ReadingProblem =>
  oneOf(READING_PROBLEMS, code ?? "") ?? "other";

const toHealth = (
  dto: Pick<
    SourceControlApiDto,
    "openPostings" | "lastReadOn" | "failedNights" | "failureReason"
  >,
): SourceHealth => ({
  openPostings: dto.openPostings,
  lastReadOn: dto.lastReadOn ?? null,
  failedNights: dto.failedNights,
  problem: dto.failureReason ? toProblem(dto.failureReason) : null,
});

const toCounts = (
  counts: Schemas["JobSourceStepCountsReadModel"],
): SourceCounts => ({
  to_check: counts.toCheck,
  active: counts.active,
  stopped: counts.stopped,
  broken: counts.broken,
  discarded: counts.discarded,
});

export const CatalogFactory = {
  fromOverviewApi(dto: CatalogOverviewApiDto): CatalogOverview {
    return {
      countries: dto.countries.map((country) => ({
        countryCode: country.countryCode,
        readySince: country.readySince,
        sources: toCounts(country.sources),
        openPostings: country.openPostings,
        newPostings: country.newPostings,
        undatedShare: country.undatedShare,
      })),
      // Un genre que l'écran ne connaît pas encore ne se devine pas : il se tait.
      todo: dto.todo.flatMap((item) => {
        const kind = oneOf(TODO_KINDS, item.kind);
        return kind
          ? {
              kind,
              countryCode: item.countryCode ?? null,
              sourceId: item.sourceId ?? null,
              sourceName: item.sourceName ?? null,
              problem: item.reason ? toProblem(item.reason) : null,
              lastReadOn: item.lastReadOn ?? null,
            }
          : [];
      }),
      lastNight: dto.lastNight
        ? CatalogFactory.fromNightApi(dto.lastNight)
        : null,
      apify: dto.apify && {
        limitUsd: dto.apify.limitUsd,
        remainingUsd: dto.apify.remainingUsd,
        renewsAt: dto.apify.renewsAt,
      },
    };
  },

  fromSourcesApi(dto: JobSourcesApiDto): JobSourcesPage {
    return {
      sources: dto.sources.map((source) => ({
        id: source.id,
        name: source.name,
        category: source.category,
        siteUrl: source.siteUrl,
        listUrl: source.listUrl,
        step: toSourceStep(source.step),
        stepSince: source.stepSince,
        reason: source.reason,
        ...toHealth(source),
      })),
      counts: toCounts(dto.counts),
      page: dto.page,
      total: dto.total,
    };
  },

  /** Une réponse que l'écran ne connaît pas vaut « pas encore de réponse ». */
  fromSourceApi(dto: SourceControlApiDto): SourceControl {
    const terms = oneOf(TERMS_VERDICTS, dto.terms?.verdict);
    return {
      id: dto.id,
      version: dto.version,
      countryCode: dto.countryCode,
      name: dto.name,
      category: dto.category,
      siteUrl: dto.siteUrl,
      access: {
        listUrl: dto.listUrl,
        mode: oneOf(READING_MODES, dto.mode),
        platform: dto.platform,
        linkFilter: dto.linkFilter,
        requestBody: dto.requestBody,
      },
      revision: dto.revision,
      step: toSourceStep(dto.step),
      stepSince: dto.stepSince,
      reason: dto.reason,
      ...toHealth(dto),
      robots: dto.robots && CatalogFactory.fromRobotsApi(dto.robots),
      terms:
        dto.terms && terms
          ? {
              verdict: terms,
              note: dto.terms.note,
              reviewerName: dto.terms.reviewerName,
              reviewedOn: dto.terms.reviewedOn,
            }
          : null,
      missing: known(MISSING_CHECKS, dto.missing),
      refusals: known(READING_REFUSALS, dto.refusals),
      lastTrial: dto.lastTrial
        ? CatalogFactory.fromTrialApi(dto.lastTrial)
        : null,
    };
  },

  fromNightApi(dto: NightApiDto): NightReport {
    const { failures, ...night } = dto;
    return {
      ...night,
      failures: failures.map(({ reason, ...failure }) => ({
        ...failure,
        problem: toProblem(reason),
      })),
    };
  },

  fromMonthApi(dto: SearchMonthApiDto): SearchMonth {
    return {
      month: dto.month,
      searches: dto.searches,
      ai: dto.ai.flatMap(({ usage, ...line }) => {
        const known = oneOf(AI_USAGES, usage);
        return known ? { usage: known, ...line } : [];
      }),
      apify: dto.apify && {
        usedUsd: dto.apify.usedUsd,
        limitUsd: dto.apify.limitUsd,
      },
      credits: dto.credits,
      withoutResult: dto.withoutResult,
    };
  },

  fromPostingsApi(dto: CatalogPostingsApiDto): CatalogPosting[] {
    return dto.postings.map((posting) => ({
      id: posting.id,
      title: posting.title,
      company: posting.company,
      city: posting.city,
      sourceName: posting.sourceName,
      addedOn: posting.addedOn,
      hasContact: posting.hasContact,
    }));
  },

  /** Les textes viennent d'un site inconnu : gardés tels quels, affichés comme du texte. */
  fromTrialApi(dto: SourceTrialApiDto): SourceTrial {
    return {
      revision: dto.revision,
      requestedAt: dto.requestedAt,
      state: oneOf(TRIAL_STATES, dto.state) ?? "failed",
      readCount: dto.readCount ?? 0,
      costUsdMicros: dto.costUsdMicros,
      linksFound: dto.linksFound,
      problem: dto.failure ? toProblem(dto.failure) : null,
      suggestedLinkFilter: dto.suggestedLinkFilter,
      postings: dto.postings.map((posting) => ({
        url: posting.url,
        title: posting.title,
        company: posting.company,
        location: posting.location,
        contract: posting.contractType
          ? (oneOf(CONTRACTS, posting.contractType) ?? "other")
          : null,
        salary: posting.salary,
        postedOn: posting.postedOn,
        deadline: posting.deadline,
        isRemote: posting.isRemote,
        missions: posting.missions,
        skills: posting.skills,
        hasContact: posting.hasContact,
        readByAi: posting.readByAi,
      })),
      refused: dto.refused.map(({ url, reason }) => ({
        url,
        problem: toProblem(reason),
      })),
    };
  },

  fromRobotsApi(dto: SourceRobotsApiDto): SourceRobots {
    return {
      verdict: oneOf(ROBOTS_VERDICTS, dto.verdict) ?? "unreachable",
      delaySeconds: dto.delaySeconds,
      checkedAt: dto.checkedAt,
    };
  },

  toImportApi(command: ImportJobSourcesCommand): FormData {
    const data = new FormData();
    data.append("file", command.file, command.fileName);
    data.append("isCountryConfirmed", String(command.isCountryConfirmed));
    return data;
  },
};
