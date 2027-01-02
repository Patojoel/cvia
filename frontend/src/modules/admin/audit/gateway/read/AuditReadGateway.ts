import type { AuditFilter, AuditPage } from "../../models/AuditEntry";

export interface AuditReadGateway {
  listEntries(filter: AuditFilter, signal?: AbortSignal): Promise<AuditPage>;
}
