import { describe, expect, it } from "vitest";

import { canRewriteDescription } from "../../models/ProjectDescription";
import { addressRetry, projectRetry } from "../../models/retry";

const network = { kind: "network" } as const;
const refused = { kind: "conflict" } as const;

describe("Relancer une action sur l'adresse du portfolio", () => {
  const screen = { canPublish: true, isAsking: false, canAddToCv: true };

  it("la même action après une panne", () => {
    for (const action of ["publish", "settings", "addToCv"] as const)
      expect(addressRetry({ action, error: network }, screen)).toBe(action);
  });

  it("le retrait seulement si la confirmation est ouverte", () => {
    const failed = { action: "remove", error: network } as const;
    expect(addressRetry(failed, screen)).toBeNull();
    expect(addressRetry(failed, { ...screen, isAsking: true })).toBe("remove");
  });

  it("rien après un refus, sans échec, ou si l'écran ne le permet plus", () => {
    expect(addressRetry({ action: "publish", error: refused }, screen)).toBe(
      null,
    );
    expect(addressRetry(null, screen)).toBeNull();
    expect(
      addressRetry(
        { action: "publish", error: network },
        { ...screen, canPublish: false },
      ),
    ).toBeNull();
  });
});

describe("Relancer une action sur une réalisation", () => {
  const screen = { isAsking: false, savedImageIds: ["i1"] };

  it("l'envoi après une panne", () => {
    const failed = { target: { kind: "send" }, error: network } as const;
    expect(projectRetry(failed, screen)).toEqual({ kind: "send" });
  });

  it("le retrait d'une photo tant qu'elle est là", () => {
    const failed = {
      target: { kind: "image", imageId: "i1" },
      error: network,
    } as const;
    expect(projectRetry(failed, screen)).toEqual(failed.target);
    expect(projectRetry(failed, { ...screen, savedImageIds: [] })).toBeNull();
  });

  it("la suppression seulement si la confirmation est ouverte", () => {
    const failed = { target: { kind: "delete" }, error: network } as const;
    expect(projectRetry(failed, screen)).toBeNull();
    expect(projectRetry(failed, { ...screen, isAsking: true })).toEqual({
      kind: "delete",
    });
  });

  it("rien après un refus", () => {
    expect(
      projectRetry({ target: { kind: "send" }, error: refused }, screen),
    ).toBeNull();
  });
});

describe("Refaire écrire une description échouée", () => {
  it("quand l'assistant était en panne", () => {
    for (const code of ["AI_UNAVAILABLE", "AI_FAILED", null])
      expect(canRewriteDescription(code)).toBe(true);
    expect(canRewriteDescription("AI_TOO_MANY_REJECTIONS")).toBe(false);
  });
});
