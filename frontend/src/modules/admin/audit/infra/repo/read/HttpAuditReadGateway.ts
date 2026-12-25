import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AuditReadGateway } from "../../../gateway/read/AuditReadGateway";
import type { AuditAction } from "../../../models/AuditEntry";
import { AUDIT_API_ROUTES } from "../api-routes/audit-api-routes";
import { AuditFactory, type AuditEntriesApiDto } from "../factory/AuditFactory";

export class HttpAuditReadGateway
  extends HttpProvider
  implements AuditReadGateway
{
  async listEntries(
    { action, before }: { action: AuditAction | null; before: string | null },
    signal?: AbortSignal,
  ) {
    const dto = await this.getWithResult<AuditEntriesApiDto>({
      url: AUDIT_API_ROUTES.entries(action, before),
      signal,
    });
    return AuditFactory.fromApi(dto);
  }
}
