import { describe, expect, it } from "vitest";

import { qrPath, qrPixelScale } from "../../models/qrCode";

describe("QR code", () => {
  it("dessine un carré par case noire", () => {
    expect(
      qrPath({
        size: 2,
        data: [
          [true, false],
          [false, true],
        ],
      }),
    ).toBe("M0 0h1v1h-1zM1 1h1v1h-1z");
  });

  it("donne une image d'au moins 1 024 px à cases entières", () => {
    expect(qrPixelScale(41) * 41).toBeGreaterThanOrEqual(1024);
    expect(Number.isInteger(qrPixelScale(41))).toBe(true);
  });
});
