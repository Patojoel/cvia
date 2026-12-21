import { configureStore } from "@reduxjs/toolkit";
import { describe, expect, it } from "vitest";

import type { AppDependencies } from "@/app/config/dependencies";
import { api } from "@/app/store/api";
import { rootReducer } from "@/app/store/root-reducer";
import { InternetErrorException } from "@/shared/exceptions/InternetErrorException";

import { FakeCreditsReadGateway } from "@/modules/candidate/credits/tests/unit/FakeCreditsReadGateway";
import {
  FakeAuthReadGateway,
  FakeAuthWriteGateway,
} from "@/modules/auth/tests/unit/FakeAuthGateways";

import type { StatusReadGateway } from "../../gateway/read/StatusReadGateway";
import { statusApi } from "../../infra/api/statusApi";
import { StatusFactory } from "../../infra/repo/factory/StatusFactory";

const NOW = new Date("2026-12-20T10:00:00.000Z");

/** Fake écrit à la main (pas de mock de module, CLAUDE.md). */
class FakeStatusReadGateway implements StatusReadGateway {
  calls = 0;

  constructor(private readonly answer: () => Promise<string>) {}

  async getStatus() {
    this.calls += 1;
    return StatusFactory.fromHealth(await this.answer(), NOW);
  }
}

function setup(gateway: StatusReadGateway) {
  const extraArgument: AppDependencies = {
    auth: {
      authReadGateway: new FakeAuthReadGateway(),
      authWriteGateway: new FakeAuthWriteGateway(),
    },
    candidate: {
      credits: { creditsReadGateway: new FakeCreditsReadGateway() },
    },
    system: { status: { statusReadGateway: gateway } },
  };

  const store = configureStore({
    reducer: rootReducer,
    middleware: (getDefault) =>
      getDefault({ thunk: { extraArgument } }).concat(api.middleware),
  });

  const read = () =>
    statusApi.endpoints.getApiStatus.select()(store.getState());

  return { store, read };
}

describe("État du service", () => {
  it("est disponible quand /health répond Healthy", () => {
    expect(StatusFactory.fromHealth("Healthy\n", NOW)).toEqual({
      health: "up",
      checkedAt: "2026-12-20T10:00:00.000Z",
    });
  });

  it("est dégradé pour toute autre réponse de /health", () => {
    expect(StatusFactory.fromHealth("Degraded", NOW).health).toBe("degraded");
  });

  it("lit l'état par le gateway injecté et le garde en cache", async () => {
    const gateway = new FakeStatusReadGateway(async () => "Healthy");
    const { store, read } = setup(gateway);

    await store.dispatch(statusApi.endpoints.getApiStatus.initiate());
    await store.dispatch(statusApi.endpoints.getApiStatus.initiate());

    expect(read().data?.health).toBe("up");
    expect(gateway.calls).toBe(1);
  });

  it("rend une erreur réseau sérialisable quand l'API est injoignable", async () => {
    const gateway = new FakeStatusReadGateway(async () => {
      throw new InternetErrorException();
    });
    const { store, read } = setup(gateway);

    await store.dispatch(statusApi.endpoints.getApiStatus.initiate());

    expect(read().error).toEqual({ kind: "network" });
  });
});
