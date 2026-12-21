import { configureStore } from "@reduxjs/toolkit";
import { describe, expect, it } from "vitest";

import type { AppDependencies } from "@/app/config/dependencies";
import { api } from "@/app/store/api";
import { rootReducer } from "@/app/store/root-reducer";
import {
  FakeAuthReadGateway,
  FakeAuthWriteGateway,
} from "@/modules/auth/tests/unit/FakeAuthGateways";

import { creditsApi } from "../../infra/api/creditsApi";
import { CreditsFactory } from "../../infra/repo/factory/CreditsFactory";
import {
  shouldRecheckSoon,
  welcomeBonusToAnnounce,
  type MyCredits,
} from "../../models/MyCredits";
import { FakeCreditsReadGateway } from "./FakeCreditsReadGateway";

const WELCOME: MyCredits = {
  balance: 5,
  entries: [
    {
      id: "0193d5a0-0000-7000-8000-0000000000e1",
      kind: "welcome_bonus",
      amount: 5,
      createdAt: "2026-12-21T10:00:00Z",
      expiresAt: "2027-03-21T10:00:00Z",
    },
  ],
};
const EMPTY: MyCredits = { balance: 0, entries: [] };

function setup(gateway: FakeCreditsReadGateway) {
  const extraArgument = {
    auth: {
      authReadGateway: new FakeAuthReadGateway(),
      authWriteGateway: new FakeAuthWriteGateway(),
    },
    candidate: { credits: { creditsReadGateway: gateway } },
    system: {
      status: {
        statusReadGateway: { getStatus: () => Promise.reject(new Error()) },
      },
    },
  } satisfies AppDependencies;

  const store = configureStore({
    reducer: rootReducer,
    middleware: (getDefault) =>
      getDefault({ thunk: { extraArgument } }).concat(api.middleware),
  });

  return {
    store,
    read: () => creditsApi.endpoints.getMyCredits.select()(store.getState()),
  };
}

describe("Crédits (UC-020, UC-021)", () => {
  it("convertit la réponse de l'API, et garde une nature inconnue comme « other »", () => {
    expect(
      CreditsFactory.fromApi({
        balance: 5,
        entries: [
          {
            id: "a",
            kind: "welcome_bonus",
            amount: 5,
            createdAt: "2026-12-21T10:00:00Z",
            expiresAt: "2027-03-21T10:00:00Z",
          },
          {
            id: "b",
            kind: "purchase",
            amount: 20,
            createdAt: "2026-12-22T10:00:00Z",
            expiresAt: null,
          },
        ],
      }),
    ).toEqual({
      balance: 5,
      entries: [
        {
          id: "a",
          kind: "welcome_bonus",
          amount: 5,
          createdAt: "2026-12-21T10:00:00Z",
          expiresAt: "2027-03-21T10:00:00Z",
        },
        {
          id: "b",
          kind: "other",
          amount: 20,
          createdAt: "2026-12-22T10:00:00Z",
          expiresAt: null,
        },
      ],
    });
  });

  it("S6 : lit le solde et l'historique par le gateway injecté", async () => {
    const gateway = new FakeCreditsReadGateway(async () => WELCOME);
    const { store, read } = setup(gateway);

    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());

    expect(read().data).toEqual(WELCOME);
    expect(gateway.calls).toBe(1);
  });

  it("S8 R11 : annonce les crédits de bienvenue une seule fois", () => {
    expect(welcomeBonusToAnnounce(WELCOME, false)?.amount).toBe(5);
    expect(welcomeBonusToAnnounce(WELCOME, true)).toBeUndefined();
    expect(welcomeBonusToAnnounce(EMPTY, false)).toBeUndefined();
  });

  it("R7 : relit le solde bientôt si le numéro est vérifié mais les crédits pas encore arrivés", () => {
    expect(shouldRecheckSoon(EMPTY, "+237612345678")).toBe(true);
    expect(shouldRecheckSoon(EMPTY, null)).toBe(false);
    expect(shouldRecheckSoon(WELCOME, "+237612345678")).toBe(false);
  });
});
