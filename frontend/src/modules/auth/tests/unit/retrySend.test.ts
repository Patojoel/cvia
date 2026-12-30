import { describe, expect, it } from "vitest";

import { canRetryNow } from "../../models/retrySend";

describe("Refaire tout de suite l'envoi ou la vérification d'un code", () => {
  it.each(["network", "server", "unknown"] as const)(
    "après une panne (%s)",
    (kind) => expect(canRetryNow({ kind })).toBe(true),
  );

  it.each(["rateLimited", "validation", "business", "conflict"] as const)(
    "pas après une attente imposée ou un refus (%s)",
    (kind) => expect(canRetryNow({ kind })).toBe(false),
  );

  it("sans échec, rien", () => expect(canRetryNow(null)).toBe(false));
});
