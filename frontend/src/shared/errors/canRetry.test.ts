import { describe, expect, it } from "vitest";

import { canRetry } from "./canRetry";

describe("canRetry", () => {
  it.each(["network", "server", "unknown", "rateLimited"] as const)(
    "propose de refaire la même demande après « %s »",
    (kind) => expect(canRetry({ kind })).toBe(true),
  );

  it.each([
    "unauthorized",
    "forbidden",
    "notFound",
    "conflict",
    "validation",
    "business",
  ] as const)(
    "ne le propose pas après « %s » : il faut changer quelque chose",
    (kind) => expect(canRetry({ kind })).toBe(false),
  );

  it("ne le propose pas sans échec", () => expect(canRetry(null)).toBe(false));
});
