import { afterEach, beforeEach, describe, expect, it } from "vitest";

import type { AppStore } from "@/app/store/create-store";
import { createAuthPageLoader } from "@/modules/auth/infra/loaders/sessionLoaders";
import { authLocalStorage } from "@/modules/auth/infra/storage/authLocalStorage";
import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";
import { MemoryStorage } from "@/shared/test-utils/MemoryStorage";

import { referralApi } from "../../infra/api/referralApi";
import { ReferralFactory } from "../../infra/repo/factory/ReferralFactory";
import {
  friendStateOf,
  REFERRAL_CODE_POLL_MS,
  referralLink,
  referralPollingInterval,
} from "../../models/Referral";
import {
  FakeReferralReadGateway,
  NO_REFERRAL,
} from "./FakeReferralReadGateway";

const JOINED = "2026-12-20T10:00:00Z";
const REWARDED = "2026-12-22T10:00:00Z";

describe("Parrainage (UC-105, UC-106)", () => {
  const original = globalThis.localStorage;
  beforeEach(() => {
    globalThis.localStorage = new MemoryStorage() as unknown as Storage;
  });
  afterEach(() => {
    globalThis.localStorage = original;
  });

  it("convertit la réponse de l'API sans rien ajouter sur le filleul (R7)", () => {
    const dto = {
      code: null,
      creditsEach: 5,
      earnedCredits: 0,
      referredCount: 1,
      referred: [{ joinedAt: JOINED, rewardedAt: null, earnedCredits: null }],
    };

    expect(ReferralFactory.fromApi(dto)).toEqual(dto);
  });

  it("R3, R5 : un filleul attend, a rapporté des crédits, ou dépasse la limite", () => {
    const friend = { joinedAt: JOINED, rewardedAt: null, earnedCredits: null };

    expect(friendStateOf(friend)).toBe("waiting");
    expect(
      friendStateOf({ ...friend, rewardedAt: REWARDED, earnedCredits: 5 }),
    ).toBe("rewarded");
    expect(
      friendStateOf({ ...friend, rewardedAt: REWARDED, earnedCredits: 0 }),
    ).toBe("capped");
  });

  it("relit le code tant qu'il n'est pas prêt, puis plus du tout", () => {
    expect(referralPollingInterval({ ...NO_REFERRAL, code: null })).toBe(
      REFERRAL_CODE_POLL_MS,
    );
    expect(referralPollingInterval(NO_REFERRAL)).toBe(0);
    expect(referralPollingInterval(undefined)).toBe(0);
  });

  it("R2 : le lien partagé alimente le code mémorisé à l'inscription", async () => {
    const link = referralLink("https://cv.example", "K7PQ2MXA");
    expect(link).toBe("https://cv.example/auth?ref=K7PQ2MXA");

    const { store } = createTestStore();
    await createAuthPageLoader(store as unknown as AppStore)({
      request: new Request(link),
    } as Parameters<ReturnType<typeof createAuthPageLoader>>[0]);

    expect(authLocalStorage.getReferralCode()).toBe("K7PQ2MXA");
  });

  it("lit le parrainage par le gateway injecté", async () => {
    const gateway = new FakeReferralReadGateway();
    const { store } = createTestStore({
      candidate: { referral: { referralReadGateway: gateway } },
    });

    await store.dispatch(referralApi.endpoints.getMyReferral.initiate());

    expect(
      referralApi.endpoints.getMyReferral.select()(store.getState()).data,
    ).toEqual(NO_REFERRAL);
    expect(gateway.calls).toBe(1);
  });

  it("rend l'erreur de lecture sous forme d'ErrorState", async () => {
    const gateway = new FakeReferralReadGateway(() =>
      Promise.reject(new HttpException({ status: 500, message: "boom" })),
    );
    const { store } = createTestStore({
      candidate: { referral: { referralReadGateway: gateway } },
    });

    await store.dispatch(referralApi.endpoints.getMyReferral.initiate());

    expect(
      referralApi.endpoints.getMyReferral.select()(store.getState()).isError,
    ).toBe(true);
  });
});
