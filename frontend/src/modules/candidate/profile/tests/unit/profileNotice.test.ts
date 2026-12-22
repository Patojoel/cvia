import { describe, expect, it } from "vitest";

import { profileNoticeFrom } from "../../models/profileNotice";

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
