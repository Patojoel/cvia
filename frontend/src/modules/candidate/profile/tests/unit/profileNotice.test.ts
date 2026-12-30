import { describe, expect, it } from "vitest";

import { actionToRetry, profileNoticeFrom } from "../../models/profileNotice";

describe("Retour de Google sur le profil (UC-013, UC-010)", () => {
  it("un lien réussi", () => {
    expect(profileNoticeFrom(new URLSearchParams("google=linked"))).toEqual({
      tone: "success",
      id: "pages.profile.googleLinkedNotice",
    });
  });

  it("un refus garde son code", () => {
    expect(
      profileNoticeFrom(new URLSearchParams("error=GOOGLE_ACCOUNT_TAKEN")),
    ).toEqual({
      tone: "error",
      error: { kind: "business", code: "GOOGLE_ACCOUNT_TAKEN" },
    });
  });

  it("rien sinon", () => {
    expect(profileNoticeFrom(new URLSearchParams(""))).toBeNull();
  });
});

describe("Relancer une action du profil", () => {
  const action = { kind: "country", code: "CI" } as const;

  it("après une panne, la même action", () => {
    expect(
      actionToRetry({ tone: "error", error: { kind: "network" }, action }),
    ).toEqual(action);
  });

  it("rien après un refus, un retour de Google ou un succès", () => {
    expect(
      actionToRetry({ tone: "error", error: { kind: "business" }, action }),
    ).toBeNull();
    expect(
      actionToRetry(profileNoticeFrom(new URLSearchParams("error=X"))),
    ).toBeNull();
    expect(
      actionToRetry({ tone: "success", id: "pages.profile.exportDone" }),
    ).toBeNull();
    expect(actionToRetry(null)).toBeNull();
  });
});
