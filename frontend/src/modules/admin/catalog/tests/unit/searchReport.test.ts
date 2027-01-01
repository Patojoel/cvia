import { describe, expect, it } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminCatalogApi } from "../../infra/api/catalogApi";
import { CATALOG_API_ROUTES } from "../../infra/repo/api-routes/catalog-api-routes";
import {
  CatalogFactory,
  type CatalogOverviewApiDto,
} from "../../infra/repo/factory/CatalogFactory";
import { readPostingSearch } from "../../models/CatalogPosting";
import { nightCounts, type NightReport } from "../../models/NightReport";
import { aiTotal, lastMonths, readMonth } from "../../models/SearchMonth";
import { removePostingAsync } from "../../usecases/remove-posting/RemovePostingAsync";
import {
  FakeCatalogReadGateway,
  FakeCatalogWriteGateway,
} from "./FakeCatalogGateways";

const NIGHT: NightReport = {
  night: "2026-12-30",
  startedAt: "2026-12-30T23:00:00Z",
  endedAt: "2026-12-31T00:10:00Z",
  sourcesRead: 26,
  sourcesPlanned: 27,
  added: 0,
  updated: 0,
  removed: 96,
  duplicates: 41,
  money: 3,
  waiting: 0,
  aiReadings: 184,
  maxAiReadings: 300,
  aiCostUsdMicros: 215_000,
  failures: [],
};

const line = (
  usage: "reading" | "trial",
  costUsdMicros: number | null,
  unknownCalls = 0,
) => ({ usage, calls: 10, costUsdMicros, unknownCalls });

describe("Rapport de la recherche : règles d'écran (UC-122)", () => {
  it("R2 : la nuit dit toujours ses nouvelles annonces, et tait les autres zéros", () => {
    expect(nightCounts(NIGHT)).toEqual([
      { kind: "added", count: 0 },
      { kind: "duplicates", count: 41 },
      { kind: "removed", count: 96 },
      { kind: "money", count: 3 },
    ]);
  });

  it("R3 : un coût inconnu n'est jamais compté comme zéro", () => {
    expect(aiTotal([line("reading", 900, 1), line("trial", null, 2)])).toEqual({
      costUsdMicros: 900,
      unknownCalls: 3,
    });
    expect(aiTotal([line("reading", null, 4)]).costUsdMicros).toBeNull();
    expect(aiTotal([]).costUsdMicros).toBe(0);
  });

  it("propose les derniers mois, même en changeant d'année", () => {
    const months = lastMonths(new Date(2027, 1, 28), 4);
    expect(months).toEqual(["2027-02", "2027-01", "2026-12", "2026-11"]);
    expect(readMonth("2026-12", months)).toBe("2026-12");
    expect(readMonth("1999-01", months)).toBe("2027-02");
    expect(readMonth(null, months)).toBe("2027-02");
  });

  it("R14 : trois lettres au moins pour chercher une annonce", () => {
    expect(["  ab ", " comptable "].map(readPostingSearch)).toEqual([
      null,
      "comptable",
    ]);
  });
});

describe("Rapport de la recherche : contrat", () => {
  const dto: CatalogOverviewApiDto = {
    countries: [],
    apify: null,
    todo: [
      {
        kind: "source_broken",
        countryCode: "CM",
        sourceId: "1",
        sourceName: "Site 1",
        reason: "unreachable",
        lastReadOn: "2026-12-28",
      },
      {
        kind: "genre_futur",
        countryCode: null,
        sourceId: null,
        sourceName: null,
        reason: null,
        lastReadOn: null,
      },
    ],
    lastNight: {
      ...NIGHT,
      failures: [
        {
          sourceId: "1",
          name: "Site 1",
          countryCode: "CM",
          reason: "raison_future",
          failedNights: 3,
          lastReadOn: null,
        },
      ],
    },
  };

  it("R6 : un genre inconnu se tait, une raison inconnue reste lisible", () => {
    const { todo, lastNight } = CatalogFactory.fromOverviewApi(dto);
    expect(todo.map(({ kind, problem }) => [kind, problem])).toEqual([
      ["source_broken", "unreachable"],
    ]);
    expect(lastNight?.failures[0]).toMatchObject({
      problem: "other",
      failedNights: 3,
    });
  });

  it("R6 : une liste devenue vide le dit, une panne sans raison reste lisible", () => {
    const problemOf = (reason: string | null) =>
      CatalogFactory.fromNightApi({
        ...dto.lastNight!,
        failures: [
          { ...dto.lastNight!.failures[0]!, reason: reason as string },
        ],
      }).failures[0]?.problem;

    expect(problemOf("empty")).toBe("empty");
    expect(problemOf(null)).toBe("other");
  });

  it("le texte cherché ne change pas l'adresse de l'API", () => {
    expect(CATALOG_API_ROUTES.postings("CM", "a&b=c?d")).toBe(
      "admin/job-catalog/postings?countryCode=CM&text=a%26b%3Dc%3Fd",
    );
  });
});

describe("Retirer une annonce (UC-119 R14)", () => {
  const FILTER = { countryCode: "CM", text: "comptable" };

  function setup() {
    const read = new FakeCatalogReadGateway();
    const write = new FakeCatalogWriteGateway();
    const test = createTestStore({
      admin: {
        catalog: { catalogReadGateway: read, catalogWriteGateway: write },
      },
    });
    void test.dispatch(
      adminCatalogApi.endpoints.searchCatalogPostings.initiate(FILTER),
    );
    return { ...test, read, write };
  }

  it("relit la recherche après le retrait", async () => {
    const { dispatch, read, write } = setup();
    await dispatch(
      removePostingAsync({ postingId: "9", reason: "Fausse offre" }),
    ).unwrap();
    await Promise.all(dispatch(adminCatalogApi.util.getRunningQueriesThunk()));

    expect(write.sent).toEqual([{ postingId: "9", reason: "Fausse offre" }]);
    expect(read.calls.postings).toEqual([FILTER, FILTER]);
  });

  it("un refus ne relit rien", async () => {
    const { dispatch, read, write } = setup();
    write.failure = new HttpException({
      status: 404,
      message: "",
      code: "JOB_POSTING_NOT_FOUND",
    });
    const result = await dispatch(
      removePostingAsync({ postingId: "9", reason: "Fausse offre" }),
    );

    expect(removePostingAsync.rejected.match(result)).toBe(true);
    expect(read.calls.postings).toEqual([FILTER]);
  });
});
