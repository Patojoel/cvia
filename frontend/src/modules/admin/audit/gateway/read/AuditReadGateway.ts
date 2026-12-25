import type { AuditAction, AuditPage } from "../../models/AuditEntry";

export interface AuditReadGateway {
  listEntries(
    filter: { action: AuditAction | null; before: string | null },
    signal?: AbortSignal,
  ): Promise<AuditPage>;
}
