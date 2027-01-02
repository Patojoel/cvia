import { paginate } from "@/shared/utils/pagination";

import type { AuditReadGateway } from "../../gateway/read/AuditReadGateway";
import type { AuditEntry, AuditFilter } from "../../models/AuditEntry";

export class FakeAuditReadGateway implements AuditReadGateway {
  /** Tout le journal, découpé comme le fait l'API. */
  entries: AuditEntry[] = [];
  requests: AuditFilter[] = [];

  async listEntries(filter: AuditFilter) {
    this.requests.push(filter);
    const { items, page, total } = paginate(
      this.entries.filter(
        ({ action }) => filter.action === null || action === filter.action,
      ),
      filter.page,
      filter.size,
    );
    return { entries: items, page, total };
  }
}
