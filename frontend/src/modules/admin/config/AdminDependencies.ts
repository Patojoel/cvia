import type { AccountsReadGateway } from "../accounts/gateway/read/AccountsReadGateway";
import type { AccountsWriteGateway } from "../accounts/gateway/write/AccountsWriteGateway";
import type { AiReadGateway } from "../ai/gateway/read/AiReadGateway";
import type { AiWriteGateway } from "../ai/gateway/write/AiWriteGateway";
import type { AuditReadGateway } from "../audit/gateway/read/AuditReadGateway";
import type { BillingReadGateway } from "../billing/gateway/read/BillingReadGateway";
import type { BillingWriteGateway } from "../billing/gateway/write/BillingWriteGateway";
import type { CatalogReadGateway } from "../catalog/gateway/read/CatalogReadGateway";
import type { CatalogWriteGateway } from "../catalog/gateway/write/CatalogWriteGateway";
import type { MetricsReadGateway } from "../metrics/gateway/read/MetricsReadGateway";

export interface AdminDependencies {
  accounts: {
    accountsReadGateway: AccountsReadGateway;
    accountsWriteGateway: AccountsWriteGateway;
  };
  ai: { aiReadGateway: AiReadGateway; aiWriteGateway: AiWriteGateway };
  billing: {
    billingReadGateway: BillingReadGateway;
    billingWriteGateway: BillingWriteGateway;
  };
  catalog: {
    catalogReadGateway: CatalogReadGateway;
    catalogWriteGateway: CatalogWriteGateway;
  };
  audit: { auditReadGateway: AuditReadGateway };
  metrics: { metricsReadGateway: MetricsReadGateway };
}
