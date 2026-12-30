import { describe, expect, it } from "vitest";

import {
  displayName,
  initials,
  longestWordWidth,
} from "../../models/displayName";
import { framing } from "../../models/framing";
import { yearsOfWork } from "../../models/yearsOfWork";
import { tourPosition } from "../../infra/ui/site/useSiteAutoScroll";

describe("Cadre d'une photo (UC-118 R4)", () => {
  it.each([
    ["photo en largeur", 1600, 1067, 4 / 3, "fill"],
    ["photo carrée", 1000, 1000, 4 / 3, "fill"],
    [
      "capture d'ordinateur : ses côtés portent du texte",
      1600,
      1000,
      4 / 3,
      "whole",
    ],
    ["capture d'ordinateur dans un cadre large", 1600, 1000, 5 / 3, "fill"],
    ["photo en hauteur dans un cadre large", 1067, 1600, 4 / 3, "whole"],
    ["capture de téléphone", 750, 1600, 3 / 2, "whole"],
    ["panorama", 1600, 500, 4 / 3, "whole"],
    ["photo en hauteur dans un cadre en hauteur", 1067, 1600, 2 / 3, "fill"],
    ["taille inconnue", 0, 0, 4 / 3, "whole"],
  ] as const)("%s", (_, width, height, ratio, expected) => {
    expect(framing({ width, height }, ratio)).toBe(expected);
  });
});

describe("Nom en grand", () => {
  it("met un mot par ligne, et regroupe au-delà de trois", () => {
    expect(displayName("Awa Ngono").lines).toEqual(["Awa", "Ngono"]);
    expect(displayName("  Jean-Baptiste  Nkoulou ").lines).toEqual([
      "Jean-Baptiste",
      "Nkoulou",
    ]);
    expect(displayName("Marie Claire Aimée Ngo Bassa").lines).toEqual([
      "Marie Claire",
      "Aimée Ngo",
      "Bassa",
    ]);
  });

  it("mesure la plus longue ligne : un nom plus long s'écrit plus petit", () => {
    expect(displayName("Mohammed Ali").width).toBeGreaterThan(
      displayName("Willy Ali").width,
    );
    expect(displayName("").lines).toEqual([]);
    expect(displayName("").width).toBeGreaterThan(0);
  });

  it("mesure le mot le plus long, pour ne jamais le couper", () => {
    expect(longestWordWidth("Anne-Marie Bidoungoumbayila")).toBeGreaterThan(
      longestWordWidth("Mireille Etoa"),
    );
    expect(longestWordWidth("Awa Etoa")).toBe(longestWordWidth("Etoa Awa Eto"));
    expect(longestWordWidth(" ")).toBeGreaterThan(0);
  });

  it("donne deux initiales au plus", () => {
    expect(initials("Mireille Claire Etoa")).toBe("ME");
    expect(initials("awa")).toBe("A");
    expect(initials(" ")).toBe("");
  });
});

describe("Années de travail", () => {
  const today = new Date(2026, 11, 28);
  const job = (start: string, end: string) => ({
    title: "",
    company: "",
    city: "",
    start,
    end,
  });

  it("compte jusqu'à aujourd'hui un poste toujours occupé", () => {
    expect(yearsOfWork([job("2015", "")], today)).toBe(11);
    expect(yearsOfWork([job("2024-06", "")], today)).toBe(2);
  });

  it("ne compte pas deux fois deux postes tenus en même temps, ni un trou", () => {
    expect(
      yearsOfWork(
        [job("2018-01", "2022-01"), job("2019-01", "2021-01")],
        today,
      ),
    ).toBe(4);
    expect(yearsOfWork([job("2010", "2012"), job("2020", "2023")], today)).toBe(
      5,
    );
  });

  it("se tait sans date utilisable ou avant un an", () => {
    expect(yearsOfWork([], today)).toBeNull();
    expect(yearsOfWork([job("", ""), job("été", "2020")], today)).toBeNull();
    expect(yearsOfWork([job("2026-08", "")], today)).toBeNull();
    expect(yearsOfWork([job("2030", "")], today)).toBeNull();
  });
});

describe("Visite automatique d'un aperçu", () => {
  it("part du haut, descend, puis revient", () => {
    expect(tourPosition(0)).toBe(0);
    expect(tourPosition(10_000)).toBe(1);
    expect(tourPosition(15_800)).toBe(0);
    expect(tourPosition(5_000)).toBeGreaterThan(0);
    expect(tourPosition(5_000)).toBeLessThan(1);
  });
});
