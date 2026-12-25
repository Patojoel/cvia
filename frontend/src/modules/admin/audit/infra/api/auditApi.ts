import { api, gatewayQuery } from "@/app/store/api";

import type { AuditAction, AuditPage } from "../../models/AuditEntry";

export const adminAuditApi = api.injectEndpoints({
  endpoints: (build) => ({
    listAuditEntries: build.infiniteQuery<
      AuditPage,
      AuditAction | null,
      string | null
    >({
      infiniteQueryOptions: {
        initialPageParam: null,
        getNextPageParam: (lastPage) => lastPage.nextCursor ?? undefined,
      },
      queryFn: gatewayQuery(
        (
          { admin },
          {
            queryArg,
            pageParam,
          }: { queryArg: AuditAction | null; pageParam: string | null },
          signal,
        ) =>
          admin.audit.auditReadGateway.listEntries(
            { action: queryArg, before: pageParam },
            signal,
          ),
      ),
      providesTags: [{ type: "AdminAudit", id: "LIST" }],
    }),
  }),
});

export const { useListAuditEntriesInfiniteQuery } = adminAuditApi;
