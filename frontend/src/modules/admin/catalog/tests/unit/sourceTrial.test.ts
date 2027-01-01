import { describe, expect, it, vi } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminCatalogApi } from "../../infra/api/catalogApi";
import {
  CatalogFactory,
  type SourceTrialApiDto,
} from "../../infra/repo/factory/CatalogFactory";
import {
  canActivate,
  canTry,
  trialOutcome,
  trialPollingInterval,
} from "../../models/SourceTrial";
import { activateSourceAsync } from "../../usecases/activate-source/ActivateSourceAsync";
import { stopSourceAsync } from "../../usecases/stop-source/StopSourceAsync";
import { trySourceAsync } from "../../usecases/try-source/TrySourceAsync";
import {
  FakeCatalogReadGateway,
  FakeCatalogWriteGateway,
  sourceControl,
  sourceTrial,
} from "./FakeCatalogGateways";

const DTO: SourceTrialApiDto = {
  jobId: "j1",
  revision: 2,
  requestedAt: "2026-12-31T09:00:00Z",
  state: "done",
  errorCode: null,
  readCount: 1,
  costUsdMicros: 1200,
  linksFound: 24,
  failure: null,
  suggestedLinkFilter: "/offre/",
  postings: [
    {
      url: "https://site-1.test/offre/1",
      title: "Comptable",
      company: "",
      location: "Douala",
      contractType: "cdi",
      salary: "",
      postedOn: "2026-12-29",
      deadline: null,
      isRemote: false,
      isResidentsOnly: false,
      missions: ["Tenir la caisse"],
      skills: [],
      hasContact: true,
      readByAi: false,
    },
  ],
  refused: [{ url: "https://site-1.test/offre/2", reason: "money" }],
};

describe("Essai d'un site : règles d'écran (UC-119 R10, R11)", () => {
  it("dit où en est l'essai", () => {
    const outcome = (lastTrial: Parameters<typeof sourceTrial>[0] | null) =>
      trialOutcome(
        sourceControl({ lastTrial: lastTrial && sourceTrial(lastTrial) }),
      );
    expect([
      outcome(null),
      outcome({ state: "running", readCount: 0 }),
      outcome({ state: "failed" }),
      outcome({ readCount: 0 }),
      outcome({}),
    ]).toEqual(["none", "running", "failed", "unread", "read"]);
  });

  it("un essai réussi sur une autre adresse ne prouve plus rien", () => {
    expect(
      trialOutcome(sourceControl({ revision: 3, lastTrial: sourceTrial() })),
    ).toBe("outdated");
  });

  it("l'essai s'ouvre quand il ne manque que lui, un à la fois", () => {
    const running = sourceTrial({ state: "running" });
    expect([
      canTry(sourceControl({ missing: ["trial"] })),
      canTry(sourceControl({ missing: [], lastTrial: sourceTrial() })),
      canTry(sourceControl({ missing: ["terms", "trial"] })),
      canTry(sourceControl({ missing: ["trial"], lastTrial: running })),
      canTry(sourceControl({ missing: [], refusals: ["terms_forbidden"] })),
      canTry(sourceControl({ missing: [], step: "discarded" })),
    ]).toEqual([true, true, false, false, false, false]);
  });

  it("un site s'active quand il ne manque plus rien, même arrêté avant", () => {
    const ready = { missing: [] };
    expect([
      canActivate(sourceControl(ready)),
      canActivate(sourceControl({ ...ready, step: "stopped" })),
      canActivate(sourceControl({ ...ready, step: "broken" })),
      canActivate(sourceControl({ ...ready, step: "active" })),
      canActivate(sourceControl({ ...ready, step: "discarded" })),
      canActivate(sourceControl({ missing: ["trial"] })),
      canActivate(sourceControl({ ...ready, refusals: ["robots_forbidden"] })),
    ]).toEqual([true, true, true, false, false, false, false]);
  });

  it("ne se relit que pendant l'essai", () => {
    const running = sourceTrial({ state: "running" });
    expect([
      trialPollingInterval(undefined),
      trialPollingInterval(sourceControl()),
      trialPollingInterval(sourceControl({ lastTrial: sourceTrial() })),
      trialPollingInterval(sourceControl({ lastTrial: running })),
    ]).toEqual([0, 0, 0, 3000]);
  });
});

describe("Essai d'un site : contrat", () => {
  it("garde les champs vides et dit pourquoi une page est laissée", () => {
    const trial = CatalogFactory.fromTrialApi(DTO);
    expect(trial.postings[0]).toMatchObject({
      title: "Comptable",
      company: "",
      contract: "cdi",
      deadline: null,
      hasContact: true,
    });
    expect(trial.refused).toEqual([
      { url: "https://site-1.test/offre/2", problem: "money" },
    ]);
  });

  it("un code nouveau ne casse pas l'écran", () => {
    const trial = CatalogFactory.fromTrialApi({
      ...DTO,
      state: "paused",
      readCount: null,
      failure: "solar_storm",
      refused: [{ url: "https://site-1.test/offre/2", reason: "moon" }],
      postings: [{ ...DTO.postings[0]!, contractType: "saisonnier" }],
    });
    expect(trial).toMatchObject({
      state: "failed",
      readCount: 0,
      problem: "other",
      refused: [{ problem: "other" }],
      postings: [{ contract: "other" }],
    });
  });
});

describe("Essai d'un site : écritures", () => {
  it("après l'essai, l'activation et l'arrêt, la fiche est relue", async () => {
    const read = new FakeCatalogReadGateway();
    const write = new FakeCatalogWriteGateway();
    const { dispatch } = createTestStore({
      admin: {
        catalog: { catalogReadGateway: read, catalogWriteGateway: write },
      },
    });
    await dispatch(
      adminCatalogApi.endpoints.getJobSource.initiate("1"),
    ).unwrap();

    const steps = [
      () => dispatch(trySourceAsync({ sourceId: "1", idempotencyKey: "k1" })),
      () => dispatch(activateSourceAsync({ sourceId: "1" })),
      () => dispatch(stopSourceAsync({ sourceId: "1", reason: null })),
    ];
    for (const [index, step] of steps.entries()) {
      await step().unwrap();
      await vi.waitFor(() => expect(read.calls.source).toBe(index + 2));
    }

    expect(write.sent).toEqual([
      { sourceId: "1", idempotencyKey: "k1" },
      { sourceId: "1" },
      { sourceId: "1", reason: null },
    ]);
  });
});
