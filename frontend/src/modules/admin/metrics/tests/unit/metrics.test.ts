import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminMetricsApi } from "../../infra/api/metricsApi";
import { MetricsFactory } from "../../infra/repo/factory/MetricsFactory";
import { reachesTarget, type BetaMetric } from "../../models/BetaMetric";
import { FakeMetricsReadGateway } from "./FakeMetricsReadGateway";

const metric = (change: Partial<BetaMetric>): BetaMetric => ({
  code: "activation",
  numerator: 58,
  denominator: 100,
  value: 0.58,
  target: 0.6,
  measured: true,
  ...change,
});

describe("Indicateurs de la bêta (UC-085)", () => {
  it("S1 : 58 % d'activation n'atteignent pas la cible de 60 %", () => {
    expect(reachesTarget(metric({}))).toBe(false);
    expect(reachesTarget(metric({ value: 0.6 }))).toBe(true);
  });

  it("un échec de lecture ou un coût doit rester sous sa cible", () => {
    const failure = { code: "link_read_failure", target: 0.3 } as const;
    expect(reachesTarget(metric({ ...failure, value: 0.12 }))).toBe(true);
    expect(reachesTarget(metric({ ...failure, value: 0.3 }))).toBe(false);
  });

  it("sans donnée, rien n'est annoncé", () => {
    expect(reachesTarget(metric({ value: null }))).toBeNull();
  });

  it("S3 : le filtre part dans la demande ; « toutes » n'envoie rien", () => {
    const now = new Date("2026-12-25T10:00:00Z");
    const period = {
      from: "2026-12-18T10:00:00.000Z",
      to: "2026-12-25T10:00:00.000Z",
    };
    expect(
      MetricsFactory.toApi(
        { period: "7d", countryCode: "CM", language: "en" },
        now,
      ),
    ).toEqual({ ...period, countryCode: "CM", language: "en" });
    expect(
      MetricsFactory.toApi(
        { period: "7d", countryCode: null, language: null },
        now,
      ),
    ).toEqual(period);
  });

  it("un indicateur inconnu de cette version du front est laissé de côté", () => {
    const known = metric({});
    expect(
      MetricsFactory.fromApi({
        metrics: [{ ...known, code: "nouveau" }, known],
      }).map((m) => m.code),
    ).toEqual(["activation"]);
  });

  it("chaque filtre a sa lecture", async () => {
    const gateway = new FakeMetricsReadGateway();
    gateway.metrics = [metric({})];
    const { dispatch } = createTestStore({
      admin: { metrics: { metricsReadGateway: gateway } },
    });
    const read = (language: "en" | null) =>
      dispatch(
        adminMetricsApi.endpoints.getBetaMetrics.initiate({
          period: "30d",
          countryCode: null,
          language,
        }),
      ).unwrap();

    expect(await read(null)).toEqual([metric({})]);
    await read("en");
    await read("en");

    expect(gateway.queries.map((q) => q.language)).toEqual([null, "en"]);
  });
});
