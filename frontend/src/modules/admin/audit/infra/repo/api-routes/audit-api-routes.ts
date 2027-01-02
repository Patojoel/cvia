import type { AuditFilter } from "../../../models/AuditEntry";

export const AUDIT_API_ROUTES = {
  entries: ({ action, page, size }: AuditFilter) => {
    const params = new URLSearchParams({
      page: String(page),
      size: String(size),
    });
    if (action) params.set("action", action);
    return `admin/audit-entries?${params.toString()}`;
  },
};
