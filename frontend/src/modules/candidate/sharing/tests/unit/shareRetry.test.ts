import { describe, expect, it } from "vitest";

import { shareRetry } from "../../models/shareRetry";

const error = { kind: "network" } as const;
const screen = { hasLink: true, isConfirming: false, phoneChoice: null };

describe("Relancer une action du partage (UC-100)", () => {
  it("la création garde le choix du numéro, ou celui fait depuis", () => {
    const failed = { action: "save", showsPhone: true, error } as const;
    const noLink = { ...screen, hasLink: false };
    expect(shareRetry(failed, noLink)).toEqual({
      action: "save",
      showsPhone: true,
    });
    expect(shareRetry(failed, { ...noLink, phoneChoice: false })).toEqual({
      action: "save",
      showsPhone: false,
    });
  });

  it("sur un lien ouvert, le réglage demandé repart", () => {
    const failed = { action: "save", showsPhone: true, error } as const;
    expect(shareRetry(failed, { ...screen, phoneChoice: false })).toEqual({
      action: "save",
      showsPhone: true,
    });
  });

  it("la fermeture seulement si la confirmation est ouverte", () => {
    const failed = { action: "close", error } as const;
    expect(shareRetry(failed, screen)).toBeNull();
    expect(shareRetry(failed, { ...screen, isConfirming: true })).toEqual({
      action: "close",
    });
  });

  it("rien après un refus", () => {
    expect(
      shareRetry({ action: "close", error: { kind: "notFound" } }, screen),
    ).toBeNull();
    expect(shareRetry(null, screen)).toBeNull();
  });
});
