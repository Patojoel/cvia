import { describe, expect, it, vi } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminAiApi } from "../../infra/api/aiApi";
import { AiFactory } from "../../infra/repo/factory/AiFactory";
import { costShare, ratioIssue, type AiCosts } from "../../models/AiCosts";
import {
  averageCostMicros,
  failureRate,
  knownCostMicros,
} from "../../models/AiUsage";
import { parsePromptVersion } from "../../models/PromptFamily";
import { activatePromptVersionAsync } from "../../usecases/activate-prompt-version/ActivatePromptVersionAsync";
import { FakeAiReadGateway, FakeAiWriteGateway } from "./FakeAiGateways";

const usage = {
  key: "cv.letter",
  calls: 10,
  actions: 8,
  actionsWithKnownCost: 4,
  knownCostUsdMicros: 2_000,
  unknownCostCalls: 5,
  failedCalls: 1,
};

const costs = (change: Partial<AiCosts> = {}): AiCosts => ({
  lines: [usage],
  totals: { ...usage, knownCostUsdMicros: 8_000 },
  revenue: [{ currency: "XAF", amountMinor: 250_000, minorPerUsd: 600 }],
  costToRevenueRatio: 0.03,
  ...change,
});

describe("Coûts IA (UC-083)", () => {
  it("R1 : le coût moyen ne divise que par les actions au coût connu", () => {
    expect(averageCostMicros(usage)).toBe(500);
    expect(failureRate(usage)).toBe(0.1);
    expect(costShare(usage, costs().totals)).toBe(0.25);
  });

  it("R3 : un coût inconnu n'est jamais 0", () => {
    const unknown = {
      ...usage,
      actionsWithKnownCost: 0,
      knownCostUsdMicros: 0,
    };
    expect(averageCostMicros(unknown)).toBeNull();
    expect(knownCostMicros(unknown)).toBeNull();
    expect(costShare(unknown, unknown)).toBe(0);
  });

  it("R2 : sans ratio, l'écran dit pourquoi", () => {
    expect(ratioIssue(costs())).toBeNull();
    expect(ratioIssue(costs({ costToRevenueRatio: null, revenue: [] }))).toBe(
      "noRevenue",
    );
    expect(
      ratioIssue(
        costs({
          costToRevenueRatio: null,
          revenue: [{ currency: "XAF", amountMinor: 1, minorPerUsd: null }],
        }),
      ),
    ).toBe("noRate");
    // Un ratio de 0 % calculé sans aucun coût connu serait faux.
    expect(
      ratioIssue(
        costs({
          costToRevenueRatio: 0,
          totals: { ...usage, actionsWithKnownCost: 0, knownCostUsdMicros: 0 },
        }),
      ),
    ).toBe("noCost");
  });

  it("un compte supprimé se lit « sans valeur », et la période devient deux dates", () => {
    const read = AiFactory.fromCostsApi({
      rows: [{ ...usage, key: "unknown" }],
      totals: { ...usage, key: null },
      revenue: [],
      costToRevenueRatio: null,
    });
    expect(read.lines[0]?.key).toBeNull();

    const now = new Date("2026-12-25T10:00:00Z");
    expect(
      AiFactory.toCostsApi({ period: "7d", groupBy: "country" }, now),
    ).toEqual({
      from: "2026-12-18T10:00:00.000Z",
      to: "2026-12-25T10:00:00.000Z",
      groupBy: "country",
    });
  });
});

describe("Versions de prompts (UC-084)", () => {
  const command = {
    prompt: "cv-assistant",
    activeVersion: "cv-assistant/v7",
    version: 2,
  };

  async function setup() {
    const read = new FakeAiReadGateway();
    const write = new FakeAiWriteGateway();
    const test = createTestStore({
      admin: { ai: { aiReadGateway: read, aiWriteGateway: write } },
    });
    await test
      .dispatch(adminAiApi.endpoints.listPrompts.initiate(undefined))
      .unwrap();
    return { ...test, read, write };
  }

  it("la version choisie est envoyée avec celle qui a été lue, puis la liste se relit", async () => {
    const { dispatch, read, write } = await setup();

    await dispatch(activatePromptVersionAsync(command)).unwrap();

    expect(write.commands).toEqual([command]);
    expect(AiFactory.toActivateApi(command)).toEqual({
      activeVersion: "cv-assistant/v7",
      version: 2,
    });
    await vi.waitFor(() => expect(read.promptReads).toBe(2));
  });

  it("RC5 : changée entre-temps par un autre admin, la liste se relit", async () => {
    const { dispatch, read, write } = await setup();
    write.failure = new HttpException({
      status: 409,
      message: "",
      code: "CONCURRENCY_CONFLICT",
    });

    await dispatch(activatePromptVersionAsync(command));

    await vi.waitFor(() => expect(read.promptReads).toBe(2));
  });

  it("la version la plus récente vient en premier", () => {
    const version = (name: string) => ({ ...usage, name });
    const [family] = AiFactory.fromPromptsApi({
      prompts: [
        {
          prompt: "cv-assistant",
          activeVersion: "cv-assistant/v8",
          version: 0,
          versions: [version("cv-assistant/v7"), version("cv-assistant/v8")],
        },
      ],
    });
    expect(family?.versions.map((v) => v.name)).toEqual([
      "cv-assistant/v8",
      "cv-assistant/v7",
    ]);
  });

  it("le nom d'une version donne sa famille et son numéro", () => {
    expect(parsePromptVersion("cv-assistant/v8")).toEqual({
      prompt: "cv-assistant",
      number: "8",
    });
    expect(parsePromptVersion("essai")).toBeNull();
  });
});
