import { describe, expect, it } from "vitest";

import {
  packSizeOf,
  packUsesOf,
  pricePerCredit,
  type CreditPack,
} from "../../models/CreditPack";

const pack = (credits: number, priceMinor: number): CreditPack => ({
  id: `p${credits}`,
  name: `Pack ${credits}`,
  credits,
  priceMinor,
  isFeatured: false,
});
const SMALL = pack(10, 1000);
const MIDDLE = pack(30, 2500);
const BIG = pack(70, 5000);
const PACKS = [SMALL, MIDDLE, BIG];

describe("Ce que vaut un pack", () => {
  const costs = { tailoredCv: 3, jobSearch: 5 };

  it.each([
    [10, { tailoredCvs: 3, jobSearches: 2 }],
    [30, { tailoredCvs: 10, jobSearches: 6 }],
    [70, { tailoredCvs: 23, jobSearches: 14 }],
    [4, { tailoredCvs: 1, jobSearches: 0 }],
  ])("%i crédits : jamais plus que ce qu'ils paient", (credits, uses) => {
    expect(packUsesOf(credits, costs)).toEqual(uses);
  });

  it("le prix d'un crédit, dans l'unité de la devise", () => {
    expect(pricePerCredit(SMALL, "XAF")).toBe(100);
    expect(pricePerCredit(MIDDLE, "XAF")).toBeCloseTo(83.33, 2);
    expect(pricePerCredit(pack(10, 1000), "EUR")).toBe(1);
  });

  it("le dessin suit le nombre de crédits, dans n'importe quel ordre", () => {
    expect([BIG, SMALL, MIDDLE].map((p) => packSizeOf(p, PACKS))).toEqual([
      "large",
      "small",
      "medium",
    ]);
    expect(packSizeOf(MIDDLE, [MIDDLE])).toBe("small");
  });
});
