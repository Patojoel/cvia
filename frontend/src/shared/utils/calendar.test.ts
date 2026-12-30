import { describe, expect, it } from "vitest";

import {
  addDays,
  closedRange,
  monthGrid,
  monthRange,
  monthsInBounds,
  moveFocus,
  pickDay,
} from "./calendar";

const bounds = { min: "2026-10-29", max: "2026-12-28" };

describe("le calendrier", () => {
  it("ajoute des jours d'un mois et d'une année à l'autre", () => {
    expect(addDays("2026-12-28", -60)).toBe("2026-10-29");
    expect(addDays("2026-12-31", 1)).toBe("2027-01-01");
  });

  it("range un mois en semaines, lundi ou dimanche d'abord", () => {
    const monday = monthGrid("2026-12", 1);
    expect(monday[0]).toEqual([
      null,
      "2026-12-01",
      "2026-12-02",
      "2026-12-03",
      "2026-12-04",
      "2026-12-05",
      "2026-12-06",
    ]);
    expect(monday.at(-1)?.filter(Boolean).at(-1)).toBe("2026-12-31");
    expect(monday.every((week) => week.length === 7)).toBe(true);
    expect(monthGrid("2026-12", 0)[0]?.indexOf("2026-12-01")).toBe(2);
  });

  it("un jour, puis une période, puis on recommence", () => {
    const one = pickDay(null, "2026-12-20");
    expect(closedRange(one)).toEqual({ from: "2026-12-20", to: "2026-12-20" });
    const range = pickDay(one, "2026-12-07");
    expect(range).toEqual({ from: "2026-12-07", to: "2026-12-20" });
    expect(pickDay(range, "2026-12-25")).toEqual({
      from: "2026-12-25",
      to: null,
    });
  });

  it("un mois s'arrête à aujourd'hui", () => {
    expect(monthRange("2026-12", bounds)).toEqual({
      from: "2026-12-01",
      to: "2026-12-28",
    });
    expect(monthRange("2026-11", bounds)).toEqual({
      from: "2026-11-01",
      to: "2026-11-30",
    });
  });

  it("ne propose en raccourci que les mois entiers depuis la borne", () => {
    expect(monthsInBounds(bounds)).toEqual(["2026-12", "2026-11"]);
  });

  it("le clavier ne sort pas des bornes", () => {
    expect(moveFocus("2026-12-28", "ArrowRight", 1, bounds)).toBe("2026-12-28");
    expect(moveFocus("2026-12-10", "ArrowUp", 1, bounds)).toBe("2026-12-03");
    expect(moveFocus("2026-11-02", "PageUp", 1, bounds)).toBe("2026-10-29");
    expect(moveFocus("2026-12-10", "PageUp", 1, bounds)).toBe("2026-11-10");
    // Jeudi 10 décembre : la semaine va du lundi 7 au dimanche 13.
    expect(moveFocus("2026-12-10", "Home", 1, bounds)).toBe("2026-12-07");
    expect(moveFocus("2026-12-10", "End", 0, bounds)).toBe("2026-12-12");
    expect(moveFocus("2026-12-10", "a", 1, bounds)).toBeNull();
  });
});
