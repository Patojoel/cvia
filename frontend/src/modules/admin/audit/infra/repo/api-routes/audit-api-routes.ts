export const AUDIT_PAGE_SIZE = 20;

export const AUDIT_API_ROUTES = {
  entries: (action: string | null, before: string | null) => {
    const params = new URLSearchParams({ limit: String(AUDIT_PAGE_SIZE) });
    if (action) params.set("action", action);
    if (before) params.set("before", before);
    return `admin/audit-entries?${params.toString()}`;
  },
};
