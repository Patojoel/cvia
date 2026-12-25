import { describe, expect, it } from "vitest";

import {
  packPreview,
  readPackDraft,
  splitPacks,
  toPackDraft,
  type AdminCreditPack,
  type PackDraft,
} from "../../models/AdminCreditPack";
import {
  parseUsdRate,
  parseWelcomeBonus,
  selectCountry,
} from "../../models/CountrySettings";
import { parseMinorUnits, usdFractionDigits } from "../../models/money";
import { CAMEROON } from "./FakeBillingGateways";

const DRAFT: PackDraft = {
  nameFr: " Découverte ",
  nameEn: "Starter",
  credits: "50",
  price: "4 000",
  position: "1",
};

describe("Montants", () => {
  it("un petit coût en dollars garde deux chiffres utiles", () => {
    expect([12.4, 0, 0.6, 0.012, 0.00018].map(usdFractionDigits)).toEqual([
      2, 2, 2, 3, 5,
    ]);
  });

  it("convertit la saisie selon les décimales de la devise", () => {
    expect(parseMinorUnits("2 500", "XAF")).toBe(2500);
    expect(parseMinorUnits("19,99", "EUR")).toBe(1999);
    expect(parseMinorUnits("19.999", "EUR")).toBeNull();
    expect(parseMinorUnits("10,5", "XAF")).toBeNull();
    expect(parseMinorUnits("abc", "XAF")).toBeNull();
  });
});

describe("Packs (UC-077, UC-078)", () => {
  it("R2 : lit une saisie valide et la nettoie", () => {
    expect(readPackDraft(DRAFT, "XAF")).toEqual({
      values: {
        nameFr: "Découverte",
        nameEn: "Starter",
        credits: 50,
        priceMinor: 4000,
        position: 1,
      },
    });
  });

  it("R2 : refuse 0 et 1 001 crédits, un prix nul, un nom vide", () => {
    for (const credits of ["0", "1001"])
      expect(readPackDraft({ ...DRAFT, credits }, "XAF")).toEqual({
        issues: { credits: true },
      });
    expect(readPackDraft({ ...DRAFT, price: "0", nameEn: " " }, "XAF")).toEqual(
      { issues: { price: true, nameEn: true } },
    );
  });

  it("R2 : refuse un prix qui donnerait les crédits, ou démesuré", () => {
    const priced = (price: string) =>
      readPackDraft({ ...DRAFT, credits: "30", price }, "XAF");
    expect(priced("299")).toEqual({ issues: { price: true } });
    expect(priced("300")).toHaveProperty("values.priceMinor", 300);
    expect(priced("100000001")).toEqual({ issues: { price: true } });
  });

  it("R3 : l'aperçu montre le prix par crédit avant l'enregistrement", () => {
    expect(
      packPreview({ ...DRAFT, credits: "30", price: "25000" }, "XAF")
        ?.pricePerCredit,
    ).toBeCloseTo(833.33, 2);
    expect(packPreview({ ...DRAFT, price: "" }, "XAF")).toBeNull();
  });

  it("repart du pack existant, et sépare les packs retirés", () => {
    const pack: AdminCreditPack = {
      id: "a",
      nameFr: "Pro",
      nameEn: "Pro",
      credits: 70,
      priceMinor: 500,
      position: 2,
      isOnSale: false,
    };
    expect(toPackDraft(pack, "EUR").price).toBe("5");
    const first = { ...pack, id: "b", position: 1, isOnSale: true };
    expect(splitPacks([pack, first])).toEqual({
      onSale: [first],
      withdrawn: [pack],
    });
  });
});

describe("Réglages d'un pays (UC-081)", () => {
  it("R1, R3 : de 0 à 20 crédits de bienvenue", () => {
    expect(parseWelcomeBonus("0")).toBe(0);
    expect(parseWelcomeBonus("20")).toBe(20);
    expect(parseWelcomeBonus("21")).toBeNull();
    expect(parseWelcomeBonus("")).toBeNull();
  });

  it("refuse un taux nul", () => {
    expect(parseUsdRate("600", "XAF")).toBe(600);
    expect(parseUsdRate("0", "XAF")).toBeNull();
  });

  it("choisit le pays demandé, sinon celui de l'admin", () => {
    const ng = { ...CAMEROON, code: "NG" };
    expect(selectCountry([CAMEROON, ng], "NG", "CM")).toBe(ng);
    expect(selectCountry([CAMEROON, ng], null, "NG")).toBe(ng);
    expect(selectCountry([CAMEROON, ng], "XX", undefined)).toBe(CAMEROON);
  });
});
