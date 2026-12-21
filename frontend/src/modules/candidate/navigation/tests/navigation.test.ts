import { describe, expect, it } from "vitest";

import { candidateNavigation, withCreditsBadge } from "../navigation.config";

const links = (config: typeof candidateNavigation) =>
  config.navigation.flatMap((group) => group.links);

describe("Navigation de l'espace candidat", () => {
  it("met le solde en pastille sur le seul lien « Crédits »", () => {
    const withBadge = links(withCreditsBadge(candidateNavigation, "35"));

    expect(
      withBadge.filter((link) => link.badge).map((link) => link.titleId),
    ).toEqual(["nav.credits"]);
    expect(
      withBadge.find((link) => link.titleId === "nav.credits")?.badge,
    ).toBe("35");
  });

  it("n'affiche pas de pastille tant que le solde n'est pas connu", () => {
    expect(
      links(withCreditsBadge(candidateNavigation, undefined)).some(
        (link) => link.badge,
      ),
    ).toBe(false);
  });

  it("affiche aussi un solde à zéro", () => {
    expect(
      links(withCreditsBadge(candidateNavigation, "0")).find(
        (link) => link.titleId === "nav.credits",
      )?.badge,
    ).toBe("0");
  });
});
