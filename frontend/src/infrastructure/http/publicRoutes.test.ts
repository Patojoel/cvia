import { afterEach, beforeEach, describe, expect, it } from "vitest";

import UnauthorizedException from "@/shared/exceptions/UnauthorizedException";

import { HttpProvider } from "./HttpProvider";

class Probe extends HttpProvider {}

const originalFetch = globalThis.fetch;
let calls: { url: string; credentials?: RequestCredentials }[] = [];

beforeEach(() => {
  calls = [];
  globalThis.fetch = async (input, init) => {
    calls.push({ url: String(input), credentials: init?.credentials });
    return new Response("{}", { status: 401 });
  };
});
afterEach(() => {
  globalThis.fetch = originalFetch;
});

describe("routes publiques (UC-100)", () => {
  it("un 401 ne renouvelle aucune session et aucun cookie ne part", async () => {
    await expect(
      new Probe().getWithResult({ url: "public/abc" }),
    ).rejects.toBeInstanceOf(UnauthorizedException);

    expect(calls).toHaveLength(1);
    expect(calls[0]!.credentials).toBe("omit");
  });

  it("une route du compte garde le renouvellement de session", async () => {
    await expect(
      new Probe().getWithResult({ url: "me/portfolio" }),
    ).rejects.toBeInstanceOf(UnauthorizedException);

    expect(calls.map((c) => c.url.split("/api/v1/")[1])).toContain(
      "auth/session/refresh",
    );
  });
});
