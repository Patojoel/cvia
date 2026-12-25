import type { AuditReadGateway } from "../../gateway/read/AuditReadGateway";
import type { AuditAction, AuditPage } from "../../models/AuditEntry";

export class FakeAuditReadGateway implements AuditReadGateway {
  /** Les pages par curseur ; "" pour la première. */
  pages: Record<string, AuditPage> = {
    "": { entries: [], nextCursor: null },
  };
  requests: { action: AuditAction | null; before: string | null }[] = [];

  async listEntries(filter: {
    action: AuditAction | null;
    before: string | null;
  }) {
    this.requests.push(filter);
    return this.pages[filter.before ?? ""] ?? { entries: [], nextCursor: null };
  }
}
