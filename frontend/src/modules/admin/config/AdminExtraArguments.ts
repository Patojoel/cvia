import { lazyGateway } from "@/shared/utils/lazyGateway";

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
import type { AdminDependencies } from "./AdminDependencies";

// Tout l'espace admin est téléchargé au premier appel : un candidat ne le paie pas.
export const adminExtraArgument: AdminDependencies = {
  accounts: {
    accountsReadGateway: lazyGateway<AccountsReadGateway>(
      async () =>
        new (
          await import("../accounts/infra/repo/read/HttpAccountsReadGateway")
        ).HttpAccountsReadGateway(),
    ),
    accountsWriteGateway: lazyGateway<AccountsWriteGateway>(
      async () =>
        new (
          await import("../accounts/infra/repo/write/HttpAccountsWriteGateway")
        ).HttpAccountsWriteGateway(),
    ),
  },
  ai: {
    aiReadGateway: lazyGateway<AiReadGateway>(
      async () =>
        new (
          await import("../ai/infra/repo/read/HttpAiReadGateway")
        ).HttpAiReadGateway(),
    ),
    aiWriteGateway: lazyGateway<AiWriteGateway>(
      async () =>
        new (
          await import("../ai/infra/repo/write/HttpAiWriteGateway")
        ).HttpAiWriteGateway(),
    ),
  },
  billing: {
    billingReadGateway: lazyGateway<BillingReadGateway>(
      async () =>
        new (
          await import("../billing/infra/repo/read/HttpBillingReadGateway")
        ).HttpBillingReadGateway(),
    ),
    billingWriteGateway: lazyGateway<BillingWriteGateway>(
      async () =>
        new (
          await import("../billing/infra/repo/write/HttpBillingWriteGateway")
        ).HttpBillingWriteGateway(),
    ),
  },
  catalog: {
    catalogReadGateway: lazyGateway<CatalogReadGateway>(
      async () =>
        new (
          await import("../catalog/infra/repo/read/HttpCatalogReadGateway")
        ).HttpCatalogReadGateway(),
    ),
    catalogWriteGateway: lazyGateway<CatalogWriteGateway>(
      async () =>
        new (
          await import("../catalog/infra/repo/write/HttpCatalogWriteGateway")
        ).HttpCatalogWriteGateway(),
    ),
  },
  audit: {
    auditReadGateway: lazyGateway<AuditReadGateway>(
      async () =>
        new (
          await import("../audit/infra/repo/read/HttpAuditReadGateway")
        ).HttpAuditReadGateway(),
    ),
  },
  metrics: {
    metricsReadGateway: lazyGateway<MetricsReadGateway>(
      async () =>
        new (
          await import("../metrics/infra/repo/read/HttpMetricsReadGateway")
        ).HttpMetricsReadGateway(),
    ),
  },
};
