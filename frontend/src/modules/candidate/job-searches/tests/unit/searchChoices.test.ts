import { describe, expect, it } from "vitest";

import {
  ALL_COUNTRY_CODES,
  countryGroups,
  sortByName,
} from "../../models/Countries";
import { matchesSearch } from "../../models/searchText";
import { boundsFor, periodDates } from "../../models/SearchPeriod";
import {
  DEFAULT_CHOICES,
  effectiveCountry,
  parseChoices,
  pickCountry,
  priceFor,
  priceOfOffers,
  setRemote,
  townList,
} from "../../models/SearchChoices";

describe("UC-112 R3 : les pays", () => {
  it("243 codes, chacun une fois", () => {
    expect(ALL_COUNTRY_CODES).toHaveLength(243);
    expect(new Set(ALL_COUNTRY_CODES).size).toBe(243);
  });

  it("le compte d'abord, puis les régions, sans oublier ni répéter un pays", () => {
    const groups = countryGroups("CM");
    expect(groups.map((group) => group.key)).toEqual([
      "mine",
      "centralAfrica",
      "westAfrica",
      "restOfAfrica",
      "restOfWorld",
    ]);
    expect(groups[0]?.codes).toEqual(["CM"]);
    expect(groups[1]?.codes).toContain("GA");
    expect(groups[2]?.codes).toContain("SN");
    expect(groups[3]?.codes).toContain("KE");
    expect(groups[4]?.codes).toContain("FR");
    const all = groups.flatMap((group) => group.codes);
    expect([...all].sort()).toEqual([...ALL_COUNTRY_CODES].sort());
  });

  it("trie par nom dans la langue de l'interface", () => {
    const names: Record<string, string> = {
      DE: "Allemagne",
      EG: "Égypte",
      ES: "Espagne",
    };
    expect(
      sortByName(["ES", "DE", "EG"], (code) => names[code]!, "fr"),
    ).toEqual(["DE", "EG", "ES"]);
  });

  it("cherche sans les accents, ni les tirets, ni les majuscules", () => {
    expect(matchesSearch("Côte d’Ivoire", "cote d'iv")).toBe(true);
    expect(matchesSearch("Yaoundé", "YAOUNDE")).toBe(true);
    expect(matchesSearch("Pointe-Noire", "pointe noire")).toBe(true);
    expect(matchesSearch("Douala", "yao")).toBe(false);
  });
});

describe("UC-112 R4, R5 : le lieu", () => {
  it("le pays du compte tant que rien n'est choisi", () => {
    expect(effectiveCountry(DEFAULT_CHOICES, "CM")).toBe("CM");
  });

  it("changer de pays oublie la ville", () => {
    const douala = { ...DEFAULT_CHOICES, town: "Douala" };
    expect(pickCountry(douala, "SN", "CM").town).toBe("");
    expect(pickCountry(douala, "CM", "CM").town).toBe("Douala");
  });

  it("« Partout » n'existe qu'à distance, et n'a pas de ville", () => {
    const world = pickCountry(
      { ...DEFAULT_CHOICES, isRemote: true, town: "Douala" },
      "",
      "CM",
    );
    expect(effectiveCountry(world, "CM")).toBe("");
    expect(world.town).toBe("");
    const off = setRemote(world, false);
    expect(effectiveCountry(off, "CM")).toBe("CM");
  });

  it("un pays gardé mais inconnu revient au compte", () => {
    expect(
      effectiveCountry({ ...DEFAULT_CHOICES, countryCode: "ZZ" }, "CM"),
    ).toBe("CM");
    expect(
      effectiveCountry({ ...DEFAULT_CHOICES, countryCode: "" }, "CM"),
    ).toBe("CM");
  });

  it("la ville du CV d'abord, sans doublon, seulement au pays du compte", () => {
    expect(townList(["Kribi"], ["Douala", "Kribi"], true)).toEqual([
      "Kribi",
      "Douala",
    ]);
    expect(townList(["Kribi"], ["Dakar"], false)).toEqual(["Dakar"]);
  });

  it("relit les choix gardés, et ignore ce qui est abîmé", () => {
    const kept = {
      countryCode: "SN",
      town: "Dakar",
      isRemote: true,
      offers: 20,
    };
    expect(parseChoices(JSON.stringify(kept))).toEqual(kept);
    expect(parseChoices("{")).toEqual(DEFAULT_CHOICES);
    expect(parseChoices(null)).toEqual(DEFAULT_CHOICES);
    expect(parseChoices('{"countryCode":4,"offers":"20"}')).toEqual(
      DEFAULT_CHOICES,
    );
  });

  it("R2 : un crédit paie deux offres, arrondi au-dessus", () => {
    expect([5, 7, 10, 20].map(priceOfOffers)).toEqual([3, 4, 5, 10]);
  });

  it("R1 : le prix du nombre d'offres choisi", () => {
    const prices = [
      { offers: 10, credits: 5 },
      { offers: 20, credits: 10 },
    ];
    expect(priceFor(prices, 20)).toEqual({ offers: 20, credits: 10 });
    expect(priceFor(prices, 15)).toEqual({ offers: 10, credits: 5 });
    expect(priceFor([], 10)).toEqual({ offers: 10, credits: 5 });
  });
});

describe("UC-112 R6 : la période", () => {
  const today = "2026-12-28";

  it("60 jours en arrière au plus, jamais demain", () => {
    expect(boundsFor(today)).toEqual({ min: "2026-10-29", max: today });
  });

  it("30 jours par défaut, envoyés sans dates", () => {
    expect(periodDates({ kind: "month" }, today)).toEqual({
      from: null,
      to: null,
    });
    expect(periodDates({ kind: "today" }, today)).toEqual({
      from: today,
      to: today,
    });
    expect(periodDates({ kind: "week" }, today)).toEqual({
      from: "2026-12-22",
      to: today,
    });
    expect(
      periodDates(
        { kind: "custom", from: "2026-12-07", to: "2026-12-20" },
        today,
      ),
    ).toEqual({ from: "2026-12-07", to: "2026-12-20" });
  });

  it("des dates sorties des bornes sont ramenées dedans", () => {
    expect(
      periodDates(
        { kind: "custom", from: "2026-10-01", to: "2026-12-29" },
        today,
      ),
    ).toEqual({ from: "2026-10-29", to: today });
  });
});
