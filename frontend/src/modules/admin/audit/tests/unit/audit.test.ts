import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminAuditApi } from "../../infra/api/auditApi";
import { AUDIT_API_ROUTES } from "../../infra/repo/api-routes/audit-api-routes";
import {
  actorOf,
  groupByDay,
  readActionFilter,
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

  it("lit la page demandée, filtre gardé, et le nombre total de lignes", async () => {
    const read = new FakeAuditReadGateway();
    read.entries = ["3", "2", "1"].map((id) =>
      entry(id, `2026-12-2${id}T10:00:00Z`),
    );
    const { dispatch } = createTestStore({
      admin: { audit: { auditReadGateway: read } },
    });

    const page = await dispatch(
      adminAuditApi.endpoints.listAuditEntries.initiate({
        action: "credits.adjusted",
        page: 2,
        size: 2,
      }),
    ).unwrap();

    expect(read.requests).toEqual([
      { action: "credits.adjusted", page: 2, size: 2 },
    ]);
    expect(page.entries.map(({ id }) => id)).toEqual(["1"]);
    expect(page.total).toBe(3);
  });

  it("écrit la page et le filtre dans l'adresse de l'API", () => {
    expect(AUDIT_API_ROUTES.entries({ action: null, page: 1, size: 10 })).toBe(
      "admin/audit-entries?page=1&size=10",
    );
    expect(
      AUDIT_API_ROUTES.entries({
        action: "credits.adjusted",
        page: 3,
        size: 20,
      }),
    ).toBe("admin/audit-entries?page=3&size=20&action=credits.adjusted");
  });

  it("une action inconnue dans l'adresse montre tout le journal", () => {
    expect(
      ["credits.adjusted", "n'importe quoi", "", null].map(readActionFilter),
    ).toEqual(["credits.adjusted", null, null, null]);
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
