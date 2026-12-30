import { describe, expect, it } from "vitest";

import { authLocalStorage } from "@/modules/auth/infra/storage/authLocalStorage";
import { changeUiLanguageAsync } from "@/modules/auth/usecases/change-ui-language/ChangeUiLanguageAsync";
import { createTestStore } from "@/shared/test-utils/createTestStore";
import { MemoryStorage } from "@/shared/test-utils/MemoryStorage";

import { creditsApi } from "../../infra/api/creditsApi";
import { CreditsFactory } from "../../infra/repo/factory/CreditsFactory";
import {
  isTopUpOpen,
  NO_PACKS,
  priceInMajorUnits,
  type CreditPacks,
} from "../../models/CreditPack";
import {
  offeredReminder,
  shouldRecheckSoon,
  welcomeArrival,
  welcomeBonusToAnnounce,
  type MyCredits,
} from "../../models/MyCredits";
import { FakeCreditsReadGateway } from "./FakeCreditsReadGateway";

const WELCOME: MyCredits = {
  balance: 5,
  offered: 5,
  entries: [
    {
      id: "0193d5a0-0000-7000-8000-0000000000e1",
      kind: "welcome_bonus",
      amount: 5,
      createdAt: "2026-12-21T10:00:00Z",
      expiresAt: "2027-03-21T10:00:00Z",
    },
  ],
  pendingWelcomeBonus: 0,
};
const EMPTY: MyCredits = {
  balance: 0,
  offered: 0,
  entries: [],
  pendingWelcomeBonus: 0,
};

function setup(gateway: FakeCreditsReadGateway) {
  const { store } = createTestStore({
    candidate: { credits: { creditsReadGateway: gateway } },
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
        offered: 5,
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
            kind: "mystery",
            amount: 20,
            createdAt: "2026-12-22T10:00:00Z",
            expiresAt: null,
          },
        ],
        pendingWelcomeBonus: 0,
      }),
    ).toEqual({
      balance: 5,
      offered: 5,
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
      pendingWelcomeBonus: 0,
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

const CAMEROON: CreditPacks = {
  currency: "XAF",
  packs: [
    {
      id: "0193f2c0-0000-7000-8000-000000000001",
      name: "Découverte",
      credits: 10,
      priceMinor: 1000,
      isFeatured: false,
    },
    {
      id: "0193f2c0-0000-7000-8000-000000000002",
      name: "Standard",
      credits: 30,
      priceMinor: 2500,
      isFeatured: true,
    },
  ],
};

describe("Après la vérification du numéro (UC-021 R12)", () => {
  const NUMBER = "+237612345678";

  it("les crédits sont en route, puis arrivés", () => {
    expect(welcomeArrival(EMPTY, NUMBER, false)).toBe("arriving");
    expect(welcomeArrival(WELCOME, NUMBER, false)).toBe("none");
  });

  it("toujours rien après l'attente : le numéro les a sans doute déjà reçus", () => {
    expect(welcomeArrival(EMPTY, NUMBER, true)).toBe("missing");
  });

  it("rien à dire tant que le numéro n'est pas vérifié", () => {
    expect(welcomeArrival(EMPTY, null, true)).toBe("none");
  });
});

describe("Parrainage et corrections dans les mouvements (UC-106)", () => {
  it("reconnaît les natures « referral_bonus » et « adjustment »", () => {
    const entry = {
      id: "a",
      amount: 5,
      createdAt: "2026-12-22T10:00:00Z",
      expiresAt: null,
    };

    expect(
      CreditsFactory.fromEntryApi({ ...entry, kind: "referral_bonus" }).kind,
    ).toBe("referral_bonus");
    expect(
      CreditsFactory.fromEntryApi({ ...entry, kind: "adjustment" }).kind,
    ).toBe("adjustment");
  });

  it("R4 : les crédits du parrainage, offerts, sont rappelés avec leur échéance", () => {
    const referral: MyCredits = {
      balance: 5,
      offered: 5,
      entries: [
        {
          id: "r",
          kind: "referral_bonus",
          amount: 5,
          createdAt: "2026-12-21T10:00:00Z",
          expiresAt: "2027-03-21T10:00:00Z",
        },
      ],
      pendingWelcomeBonus: 0,
    };

    expect(offeredReminder(referral, new Date("2027-01-01T00:00:00Z"))).toEqual(
      { count: 5, expiresAt: "2027-03-21T10:00:00Z" },
    );
  });
});

describe("Packs de crédits (UC-022)", () => {
  it("convertit la réponse de l'API : le nom arrive dans la langue du compte", () => {
    const pack = {
      id: "a",
      name: "Méga",
      credits: 500,
      priceMinor: 30000,
      isFeatured: false,
    };

    expect(
      CreditsFactory.packsFromApi({ currency: "XAF", packs: [pack] }),
    ).toEqual({ currency: "XAF", packs: [pack] });
  });

  it("relit les packs quand la langue du compte change : leur nom en dépend", async () => {
    const original = globalThis.localStorage;
    globalThis.localStorage = new MemoryStorage() as unknown as Storage;
    authLocalStorage.setSignedIn(true);
    const gateway = new FakeCreditsReadGateway();
    const { store, dispatch } = createTestStore({
      candidate: { credits: { creditsReadGateway: gateway } },
    });
    await store.dispatch(creditsApi.endpoints.getMyCreditPacks.initiate());

    await dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));
    await new Promise((resolve) => setTimeout(resolve, 0));
    globalThis.localStorage = original;

    expect(gateway.packsCalls).toBe(2);
  });

  it("R2 : rend le prix dans l'unité de la devise (FCFA sans décimales)", () => {
    expect(priceInMajorUnits(2500, "XAF")).toBe(2500);
    expect(priceInMajorUnits(1999, "EUR")).toBe(19.99);
  });

  it("R6 : la recharge n'est ouverte que si le pays a des packs et une devise", () => {
    expect(isTopUpOpen(CAMEROON)).toBe(true);
    expect(isTopUpOpen(NO_PACKS)).toBe(false);
    expect(isTopUpOpen({ currency: null, packs: CAMEROON.packs })).toBe(false);
  });

  it("S1 : lit les packs du pays par le gateway injecté et les garde en cache", async () => {
    const gateway = new FakeCreditsReadGateway();
    gateway.packsAnswer = async () => CAMEROON;
    const { store } = createTestStore({
      candidate: { credits: { creditsReadGateway: gateway } },
    });

    await store.dispatch(creditsApi.endpoints.getMyCreditPacks.initiate());
    await store.dispatch(creditsApi.endpoints.getMyCreditPacks.initiate());

    expect(
      creditsApi.endpoints.getMyCreditPacks.select()(store.getState()).data,
    ).toEqual(CAMEROON);
    expect(gateway.packsCalls).toBe(1);
  });

  it("UC-024 : rappelle les crédits offerts restants et leur échéance la plus proche", () => {
    expect(offeredReminder(WELCOME, new Date("2027-01-01T00:00:00Z"))).toEqual({
      count: 5,
      expiresAt: "2027-03-21T10:00:00Z",
    });
    expect(
      offeredReminder(
        { ...WELCOME, offered: 0 },
        new Date("2027-01-01T00:00:00Z"),
      ),
    ).toBeUndefined();
    expect(
      offeredReminder(WELCOME, new Date("2027-03-22T00:00:00Z")),
    ).toBeUndefined();
  });
});
