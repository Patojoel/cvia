import { describe, expect, it } from "vitest";

import { periodRange } from "../period";

const now = new Date(2026, 11, 25, 14, 30);

describe("Période d'un écran de chiffres", () => {
  it("7 et 30 jours comptent en arrière depuis maintenant", () => {
    const days = (from: string) =>
      (now.getTime() - Date.parse(from)) / 86_400_000;
    expect(days(periodRange("7d", now).from)).toBe(7);
    expect(days(periodRange("30d", now).from)).toBe(30);
    expect(periodRange("7d", now).to).toBe(now.toISOString());
  });

  it("« ce mois » part du 1er, à l'heure de l'admin", () => {
    expect(periodRange("month", now).from).toBe(
      new Date(2026, 11, 1).toISOString(),
    );
  });

  it("12 mois restent sous la limite de 366 jours de l'API", () => {
    const { from, to } = periodRange("12m", now);
    expect(Date.parse(to) - Date.parse(from)).toBeLessThanOrEqual(
      366 * 86_400_000,
    );
  });
});
