import { describe, expect, it, vi } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminCatalogApi } from "../../infra/api/catalogApi";
import { CATALOG_API_ROUTES } from "../../infra/repo/api-routes/catalog-api-routes";
import { CatalogFactory } from "../../infra/repo/factory/CatalogFactory";
import {
  readStepFilter,
  remainingPercent,
  siteHost,
  totalSources,
} from "../../models/JobCatalog";
import { listFileIssue } from "../../models/SourceListFile";
import { importJobSourcesAsync } from "../../usecases/import-job-sources/ImportJobSourcesAsync";
import {
  FakeCatalogReadGateway,
  FakeCatalogWriteGateway,
  jobSource,
  NO_SOURCES,
} from "./FakeCatalogGateways";

const IMPORT = {
  countryCode: "GA",
  file: new Blob(["{}"]),
  fileName: "gabon.json",
  isCountryConfirmed: false,
};

const apiSource = (id: string) => {
  const { problem, ...source } = jobSource(id);
  return { ...source, failureReason: problem };
};

function setup() {
  const read = new FakeCatalogReadGateway();
  const write = new FakeCatalogWriteGateway();
  const test = createTestStore({
    admin: {
      catalog: { catalogReadGateway: read, catalogWriteGateway: write },
    },
  });
  return { ...test, read, write };
}

describe("Sources d'offres : règles d'écran (UC-119)", () => {
  it("compte les sites de toutes les étapes", () => {
    expect(
      totalSources({ ...NO_SOURCES, to_check: 80, active: 14, discarded: 6 }),
    ).toBe(100);
  });

  it("la jauge reste entre 0 et 100, même sans limite connue", () => {
    const budget = (limitUsd: number, remainingUsd: number) =>
      remainingPercent({ limitUsd, remainingUsd, renewsAt: "" });
    expect([budget(5, 3.2), budget(5, 9), budget(5, -1), budget(0, 0)]).toEqual(
      [64, 100, 0, 0],
    );
  });

  it("un filtre inconnu dans l'adresse montre tous les sites", () => {
    expect(["active", "n'importe quoi", null].map(readStepFilter)).toEqual([
      "active",
      null,
      null,
    ]);
  });

  it("un nom de site écrit en lettres cyrilliques se voit", () => {
    expect(siteHost("https://www.exemple.cm/offres")).toBe("www.exemple.cm");
    expect(siteHost("https://p\u0430ypal.test/")).toMatch(/^xn--/);
    expect(siteHost("pas une adresse")).toBe("pas une adresse");
  });

  it("R3 : seulement un classeur ou un JSON, de 5 Mo au plus", () => {
    const issue = (name: string, size: number) => listFileIssue({ name, size });
    expect([
      issue("cameroun.XLSX", 120_000),
      issue("canada.json", 1),
      issue("cameroun.xls", 10),
      issue("gabon.csv", 10),
      issue("vide.json", 0),
      issue("gros.xlsx", 5 * 1024 * 1024 + 1),
    ]).toEqual([null, null, "type", "type", "empty", "size"]);
  });
});

describe("Sources d'offres : contrat", () => {
  it("n'écrit dans l'adresse que les filtres choisis", () => {
    const list = { countryCode: "CM", page: 2, size: 20 };
    expect(CATALOG_API_ROUTES.sources({ ...list, step: null })).toBe(
      "admin/job-catalog/countries/CM/sources?page=2&size=20",
    );
    expect(CATALOG_API_ROUTES.sources({ ...list, step: "broken" })).toBe(
      "admin/job-catalog/countries/CM/sources?page=2&size=20&step=broken",
    );
  });

  it("une étape inconnue se lit « à contrôler », et le mode n'arrive pas à l'écran", () => {
    const page = CatalogFactory.fromSourcesApi({
      sources: [
        {
          ...apiSource("1"),
          step: "paused",
          mode: "html",
        },
      ],
      counts: { toCheck: 1, active: 2, stopped: 3, broken: 4, discarded: 5 },
      page: 1,
      total: 1,
    });
    expect(page.sources).toEqual([jobSource("1")]);
    expect(page.counts).toEqual({
      to_check: 1,
      active: 2,
      stopped: 3,
      broken: 4,
      discarded: 5,
    });
  });

  it("envoie le fichier avec son nom, et la confirmation du pays", () => {
    const data = CatalogFactory.toImportApi({
      ...IMPORT,
      isCountryConfirmed: true,
    });
    expect((data.get("file") as File).name).toBe("gabon.json");
    expect(data.get("isCountryConfirmed")).toBe("true");
  });
});

describe("Sources d'offres : lectures et import", () => {
  it("lit la page demandée et le nombre de sites de l'étape", async () => {
    const { dispatch, read } = setup();
    read.sources = ["1", "2", "3"].map((id) => jobSource(id));

    const page = await dispatch(
      adminCatalogApi.endpoints.listJobSources.initiate({
        countryCode: "CM",
        step: "to_check",
        page: 2,
        size: 2,
      }),
    ).unwrap();

    expect(page.sources.map(({ id }) => id)).toEqual(["3"]);
    expect(page.total).toBe(3);
    expect(read.calls.sources).toEqual([
      { countryCode: "CM", step: "to_check", page: 2, size: 2 },
    ]);
  });

  it("R2 : un import relit les pays et les sites", async () => {
    const { dispatch, read } = setup();
    await dispatch(
      adminCatalogApi.endpoints.getCatalogOverview.initiate(),
    ).unwrap();
    await dispatch(
      adminCatalogApi.endpoints.listJobSources.initiate({
        countryCode: "GA",
        step: null,
        page: 1,
        size: 10,
      }),
    ).unwrap();

    await expect(
      dispatch(importJobSourcesAsync(IMPORT)).unwrap(),
    ).resolves.toEqual({ added: 57, known: 1, withoutAddress: 1 });

    await vi.waitFor(() => {
      expect(read.calls.overview).toBe(2);
      expect(read.calls.sources).toHaveLength(2);
    });
  });

  it("R4 : un fichier qui ne dit pas son pays est refusé, avec son code", async () => {
    const { dispatch, write } = setup();
    write.failure = new HttpException({
      status: 422,
      message: "",
      code: "JOB_SOURCE_LIST_COUNTRY_UNSAID",
    });

    const result = await dispatch(importJobSourcesAsync(IMPORT));

    expect(result.payload).toMatchObject({
      code: "JOB_SOURCE_LIST_COUNTRY_UNSAID",
    });
  });
});
