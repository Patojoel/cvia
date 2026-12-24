import { describe, expect, it } from "vitest";

import { withFrenchSpacing } from "./french-spacing";

describe("withFrenchSpacing", () => {
  it("garde la ponctuation double avec le mot qui la précède", () => {
    expect(
      withFrenchSpacing({ a: "Avez-vous déjà travaillé ? Touchez « Oui »" }).a,
    ).toBe("Avez-vous déjà travaillé\u00a0? Touchez «\u00a0Oui\u00a0»");
  });

  it("ne touche pas aux pluriels", () => {
    const plural = "{count, plural, one {# crédit} other {# crédits}}";
    expect(withFrenchSpacing({ a: plural }).a).toBe(plural);
  });
});
