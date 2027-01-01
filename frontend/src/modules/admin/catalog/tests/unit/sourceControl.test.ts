import { describe, expect, it, vi } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminCatalogApi } from "../../infra/api/catalogApi";
import { CATALOG_API_ROUTES } from "../../infra/repo/api-routes/catalog-api-routes";
import {
  CatalogFactory,
  type SourceControlApiDto,
} from "../../infra/repo/factory/CatalogFactory";
import {
  isReadableMode,
  isReadingRefused,
  localDay,
  losesRobots,
  needsTermsNote,
  openableSite,
  readAccessDraft,
  readTermsDraft,
  stopsReading,
  toAccessDraft,
} from "../../models/SourceControl";
import { changeSourceAccessAsync } from "../../usecases/change-source-access/ChangeSourceAccessAsync";
import { checkSourceRobotsAsync } from "../../usecases/check-source-robots/CheckSourceRobotsAsync";
import { discardSourceAsync } from "../../usecases/discard-source/DiscardSourceAsync";
import { reopenSourceAsync } from "../../usecases/reopen-source/ReopenSourceAsync";
import {
  FakeCatalogReadGateway,
  FakeCatalogWriteGateway,
  ROBOTS_ALLOWED,
  sourceControl,
} from "./FakeCatalogGateways";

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

const DTO: SourceControlApiDto = {
  id: "1",
  version: 7,
  countryCode: "CM",
  name: "Site 1",
  category: "",
  siteUrl: "https://site-1.test/",
  listUrl: "https://site-1.test/offres",
  mode: "html",
  platform: null,
  linkFilter: "/offre/",
  requestBody: null,
  revision: 2,
  step: "to_check",
  stepSince: "2026-12-30T00:00:00Z",
  reason: null,
  openPostings: 0,
  lastReadOn: null,
  failedNights: 0,
  failureReason: null,
  robots: ROBOTS_ALLOWED,
  terms: {
    verdict: "silent",
    note: "",
    reviewerName: "Awa",
    reviewedOn: "2026-12-31",
  },
  missing: [],
  refusals: [],
  lastTrial: null,
};

describe("Contrôle d'un site : règles d'écran (UC-119)", () => {
  it("un champ vide part « pas réglé », sans espaces autour", () => {
    const { access } = sourceControl();
    expect(readAccessDraft(toAccessDraft(access))).toEqual(access);
    expect(
      readAccessDraft({
        ...toAccessDraft(access),
        listUrl: "  https://site-1.test/emplois ",
        mode: "",
        platform: "   ",
      }),
    ).toMatchObject({
      listUrl: "https://site-1.test/emplois",
      mode: null,
      platform: null,
    });
  });

  it("R6 : seule une autre adresse oblige à relire robots.txt", () => {
    const source = sourceControl({ robots: ROBOTS_ALLOWED });
    const draft = toAccessDraft(source.access);
    expect(losesRobots(source, { ...draft, mode: "rss" })).toBe(false);
    expect(
      losesRobots(source, { ...draft, listUrl: "https://site-1.test/b" }),
    ).toBe(true);
    expect(losesRobots(sourceControl(), { ...draft, listUrl: "" })).toBe(false);
  });

  it("R11 : ce que le service lit change, le site actif s'arrête ; un filtre ne l'arrête pas", () => {
    const active = sourceControl({ step: "active" });
    const draft = toAccessDraft(active.access);
    expect([
      stopsReading(active, { ...draft, listUrl: "https://site-1.test/b" }),
      stopsReading(active, { ...draft, mode: "rss" }),
      stopsReading(active, { ...draft, platform: "workday" }),
      stopsReading(active, { ...draft, requestBody: "{}" }),
      stopsReading(active, { ...draft, linkFilter: "/offre/" }),
      stopsReading(sourceControl(), { ...draft, mode: "rss" }),
    ]).toEqual([true, true, true, true, false, false]);
  });

  it("R6 : un mode que le service ne sait pas lire reste à faire", () => {
    expect(
      ([null, "browser", "manual", "html", "api"] as const).map(isReadableMode),
    ).toEqual([false, false, false, true, true]);
  });

  it("R7 : un refus propose d'écarter, sauf si c'est déjà fait", () => {
    const refusals = ["robots_forbidden" as const];
    expect([
      isReadingRefused(sourceControl({ refusals })),
      isReadingRefused(sourceControl({ refusals, step: "discarded" })),
      isReadingRefused(sourceControl()),
      isReadingRefused(undefined),
    ]).toEqual([true, false, false, false]);
  });

  it("n'ouvre jamais autre chose qu'une page web", () => {
    expect(openableSite("https://site-1.test/")).toBe("https://site-1.test/");
    expect(
      ["javascript:alert(1)", "data:text/html,x", "pas une adresse", null].map(
        openableSite,
      ),
    ).toEqual([null, null, null, null]);
  });

  it("R7 : lever une interdiction demande d'écrire pourquoi", () => {
    const needs = (
      previous: "forbidden" | "silent" | null,
      verdict: "silent" | "link_required",
      note = " ",
    ) => needsTermsNote(previous, { verdict, note });
    expect([
      needs("forbidden", "silent"),
      needs("forbidden", "silent", "Accord reçu le 2 janvier"),
      needs("forbidden", "link_required"),
      needs("silent", "silent"),
      needs(null, "silent"),
    ]).toEqual([true, false, false, false, false]);
  });

  it("R6 : les conditions partent avec un avis, un nom et un jour passé", () => {
    const draft = {
      verdict: "silent" as const,
      note: " rien sur les robots ",
      reviewerName: " Awa ",
      reviewedOn: "2026-12-31",
    };
    const read = (change: object) =>
      readTermsDraft({ ...draft, ...change }, "2026-12-31");
    expect(read({})).toEqual({
      verdict: "silent",
      note: "rien sur les robots",
      reviewerName: "Awa",
      reviewedOn: "2026-12-31",
    });
    expect([
      read({ verdict: null }),
      read({ reviewerName: " " }),
      read({ reviewedOn: "" }),
      read({ reviewedOn: "2027-01-01" }),
    ]).toEqual([null, null, null, null]);
  });

  it("le jour proposé est celui de l'appareil", () => {
    expect(localDay(new Date(2027, 0, 5, 23, 30))).toBe("2027-01-05");
  });
});

describe("Contrôle d'un site : contrat", () => {
  it("lit les quatre réponses du contrôle", () => {
    expect(CatalogFactory.fromSourceApi(DTO)).toMatchObject({
      access: { mode: "html", linkFilter: "/offre/" },
      robots: ROBOTS_ALLOWED,
      terms: { verdict: "silent", reviewerName: "Awa" },
    });
  });

  it("une réponse inconnue ne vaut jamais un accord", () => {
    const source = CatalogFactory.fromSourceApi({
      ...DTO,
      mode: "telepathy",
      robots: { ...ROBOTS_ALLOWED, verdict: "maybe" },
      terms: { ...DTO.terms!, verdict: "maybe" },
      missing: ["autre", "terms"],
      refusals: ["robots_forbidden", "autre"],
    });
    expect(source.access.mode).toBeNull();
    expect(source.robots?.verdict).toBe("unreachable");
    expect(source.terms).toBeNull();
    expect(source.missing).toEqual(["terms"]);
    expect(source.refusals).toEqual(["robots_forbidden"]);
  });

  it("écrit l'identifiant du site dans l'adresse, protégé", () => {
    expect(CATALOG_API_ROUTES.robotsCheck("a/b")).toBe(
      "admin/job-catalog/sources/a%2Fb/robots-check",
    );
  });
});

describe("Contrôle d'un site : écritures", () => {
  const open = async (test: ReturnType<typeof setup>) => {
    await test
      .dispatch(adminCatalogApi.endpoints.getJobSource.initiate("1"))
      .unwrap();
  };

  it("R6 : après chaque geste, la fiche est relue", async () => {
    const test = setup();
    await open(test);
    const { access } = sourceControl();

    await test
      .dispatch(changeSourceAccessAsync({ sourceId: "1", version: 7, access }))
      .unwrap();
    await vi.waitFor(() => expect(test.read.calls.source).toBe(2));
    await expect(
      test.dispatch(checkSourceRobotsAsync({ sourceId: "1" })).unwrap(),
    ).resolves.toEqual(ROBOTS_ALLOWED);
    await vi.waitFor(() => expect(test.read.calls.source).toBe(3));

    expect(test.write.sent).toEqual([{ sourceId: "1", version: 7, access }]);
  });

  it("R7 : écarter puis reprendre envoie le texte écrit", async () => {
    const { dispatch, write } = setup();
    await dispatch(
      discardSourceAsync({ sourceId: "1", reason: "Refuse les robots" }),
    ).unwrap();
    await dispatch(
      reopenSourceAsync({ sourceId: "1", writtenAgreement: "E-mail du 5" }),
    ).unwrap();
    expect(write.sent).toEqual([
      { sourceId: "1", reason: "Refuse les robots" },
      { sourceId: "1", writtenAgreement: "E-mail du 5" },
    ]);
  });

  it("modifiée entre-temps par un autre admin : la fiche est relue", async () => {
    const test = setup();
    await open(test);
    test.write.failure = new HttpException({
      status: 409,
      message: "",
      code: "CONCURRENCY_CONFLICT",
    });

    await test.dispatch(discardSourceAsync({ sourceId: "1", reason: "x" }));

    await vi.waitFor(() => expect(test.read.calls.source).toBe(2));
  });
});
