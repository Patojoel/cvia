import { api, gatewayQuery } from "@/app/store/api";

import type { AuditFilter, AuditPage } from "../../models/AuditEntry";

export const adminAuditApi = api.injectEndpoints({
  endpoints: (build) => ({
    listAuditEntries: build.query<AuditPage, AuditFilter>({
      queryFn: gatewayQuery(({ admin }, filter, signal) =>
        admin.audit.auditReadGateway.listEntries(filter, signal),
      ),
      providesTags: [{ type: "AdminAudit", id: "LIST" }],
    }),
  }),
});

export const { useListAuditEntriesQuery } = adminAuditApi;
