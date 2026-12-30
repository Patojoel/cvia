import { describe, expect, it } from "vitest";

import { offerLinkToRetry } from "../../models/offerRetry";

const state = { link: "https://jobs.example/1" };

describe("Relancer la lecture d'une offre en échec", () => {
  it.each(["AI_UNAVAILABLE", "AI_FAILED", null])(
    "un échec passager (%s) relit le même lien",
    (errorCode) => {
      expect(offerLinkToRetry({ source: "link", errorCode }, state)).toBe(
        state.link,
      );
    },
  );

  it.each([
    "JOB_OFFER_LINK_UNREADABLE",
    "NOT_A_JOB_OFFER",
    "AI_OUTPUT_REJECTED",
    "AI_TOO_MANY_REJECTIONS",
    "JOB_OFFER_DAILY_LIMIT",
  ])("un refus (%s) ne se relance pas", (errorCode) => {
    expect(offerLinkToRetry({ source: "link", errorCode }, state)).toBeNull();
  });

  it("sans lien connu, ou pour un texte, rien à renvoyer", () => {
    const failed = { source: "link", errorCode: "AI_FAILED" };
    expect(offerLinkToRetry(failed, null)).toBeNull();
    expect(offerLinkToRetry({ ...failed, source: "text" }, state)).toBeNull();
  });
});
