import type { components } from "@/shared/api/openapi";

import type { AuditPage } from "../../../models/AuditEntry";

export type AuditEntriesApiDto =
  components["schemas"]["AdminAuditEntriesReadModel"];

export const AuditFactory = {
  fromApi(dto: AuditEntriesApiDto): AuditPage {
    return {
      entries: dto.entries.map((entry) => ({ ...entry })),
      page: dto.page,
      total: dto.total,
    };
  },
};
