import { describe, expect, it } from "vitest";

import { InternetErrorException } from "@/shared/exceptions/InternetErrorException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import type { StatusReadGateway } from "../../gateway/read/StatusReadGateway";
import { statusApi } from "../../infra/api/statusApi";
import { statusNotice } from "../../models/ApiStatus";
import { StatusFactory } from "../../infra/repo/factory/StatusFactory";
import { FakeStatusReadGateway } from "./FakeStatusReadGateway";

const NOW = new Date("2026-12-20T10:00:00.000Z");

function setup(gateway: StatusReadGateway) {
  const { store } = createTestStore({
    system: { status: { statusReadGateway: gateway } },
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

describe("Avertissement de l'état du service", () => {
  const at = "2026-12-20T10:00:00.000Z";

  it("ne dit rien quand tout va bien ou pendant la première lecture", () => {
    expect(statusNotice({ health: "up", checkedAt: at }, false)).toBeNull();
    expect(statusNotice(undefined, false)).toBeNull();
  });

  it("prévient quand l'API ne répond pas, ou répond dégradée", () => {
    expect(statusNotice(undefined, true)).toBe("offline");
    expect(statusNotice({ health: "degraded", checkedAt: at }, false)).toBe(
      "degraded",
    );
  });
});
