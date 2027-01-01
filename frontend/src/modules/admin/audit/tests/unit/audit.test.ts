import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminAuditApi } from "../../infra/api/auditApi";
import { AUDIT_API_ROUTES } from "../../infra/repo/api-routes/audit-api-routes";
import {
  actorOf,
  groupByDay,
  shortId,
  type AuditEntry,
} from "../../models/AuditEntry";
import { FakeAuditReadGateway } from "./FakeAuditReadGateway";

const entry = (id: string, occurredAt: string): AuditEntry => ({
  id,
  occurredAt,
  actorId: null,
  action: "credits.adjusted",
  targetId: "u1",
  reason: null,
  changes: [],
});

describe("Journal (UC-086)", () => {
  it("UC086: raccourcit un identifiant, jamais un titre de la même longueur", () => {
    const title = "Comptable confirmé pour une PME sawa";

    expect(title).toHaveLength(36);
    expect(shortId(title)).toBe(title);
    expect(shortId("0193d5a0-0000-7000-8000-00000000ad01")).toBe("0193d5a0");
  });

  it("demande la page suivante avec le curseur, filtre gardé", async () => {
    const read = new FakeAuditReadGateway();
    read.pages = {
      "": { entries: [entry("2", "2026-12-23T10:00:00Z")], nextCursor: "c1" },
      c1: { entries: [entry("1", "2026-12-22T10:00:00Z")], nextCursor: null },
    };
    const { dispatch } = createTestStore({
      admin: { audit: { auditReadGateway: read } },
    });
    const list = adminAuditApi.endpoints.listAuditEntries;

    const first = dispatch(list.initiate("credits.adjusted"));
    await first;
    const next = await dispatch(
      list.initiate("credits.adjusted", { direction: "forward" }),
    );

    expect(read.requests).toEqual([
      { action: "credits.adjusted", before: null },
      { action: "credits.adjusted", before: "c1" },
    ]);
    expect(next.data?.pages.flatMap((p) => p.entries.map((e) => e.id))).toEqual(
      ["2", "1"],
    );
    expect(next.hasNextPage).toBe(false);
    first.unsubscribe();
  });

  it("encode le filtre et le curseur dans l'adresse", () => {
    expect(AUDIT_API_ROUTES.entries(null, null)).toBe(
      "admin/audit-entries?limit=20",
    );
    expect(AUDIT_API_ROUTES.entries("credits.adjusted", "a+b=")).toBe(
      "admin/audit-entries?limit=20&action=credits.adjusted&before=a%2Bb%3D",
    );
  });

  it("dit qui a agi et range par jour", () => {
    expect(actorOf(null, "me")).toBe("operator");
    expect(actorOf("me", "me")).toBe("you");
    expect(actorOf("x", "me")).toBe("other");
    expect(
      groupByDay([
        entry("3", "2026-12-23T12:00:00Z"),
        entry("2", "2026-12-23T11:00:00Z"),
        entry("1", "2026-12-21T12:00:00Z"),
      ]).map((day) => day.entries.length),
    ).toEqual([2, 1]);
  });
});
