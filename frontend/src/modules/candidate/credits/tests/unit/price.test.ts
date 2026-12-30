import { describe, expect, it } from "vitest";

import { priceOf } from "../../models/Price";

const credits = (balance: number, offered: number) => ({ balance, offered });

describe("Ce que coûte une action, et ce qui est offert (UC-021 R13)", () => {
  it("un compte neuf paie avec ses crédits offerts", () => {
    expect(priceOf(3, credits(5, 5))).toEqual({
      cost: 3,
      offered: 3,
      kind: "offered",
    });
  });

  it("les crédits offerts partent en premier, le reste vient du solde acheté", () => {
    expect(priceOf(3, credits(12, 2))).toEqual({
      cost: 3,
      offered: 2,
      kind: "mixed",
    });
  });

  it("sans crédit offert, tout vient du solde acheté", () => {
    expect(priceOf(3, credits(10, 0)).kind).toBe("bought");
  });

  it("un solde trop court ne promet rien : l'action ne partira pas", () => {
    expect(priceOf(3, credits(2, 2))).toEqual({
      cost: 3,
      offered: 0,
      kind: "bought",
    });
  });

  it("tant que le solde n'est pas lu, seul le prix s'affiche", () => {
    expect(priceOf(3, undefined).kind).toBe("bought");
  });
});
