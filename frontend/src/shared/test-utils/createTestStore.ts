import { configureStore, createListenerMiddleware } from "@reduxjs/toolkit";

import type { AppDependencies } from "@/app/config/dependencies";
import type { Announce } from "@/app/store/announce-when";
import { api } from "@/app/store/api";
import { registerCacheInvalidations } from "@/app/store/cache-invalidations";
import type { AppDispatch } from "@/app/store/create-store";
import type { AppStartListening } from "@/app/store/listener";
import { registerSuccessAnnouncements } from "@/app/store/success-announcements";
import { rootReducer } from "@/app/store/root-reducer";
import {
  FakeAccountsReadGateway,
  FakeAccountsWriteGateway,
} from "@/modules/admin/accounts/tests/unit/FakeAccountsGateways";
import {
  FakeAiReadGateway,
  FakeAiWriteGateway,
} from "@/modules/admin/ai/tests/unit/FakeAiGateways";
import { FakeAuditReadGateway } from "@/modules/admin/audit/tests/unit/FakeAuditReadGateway";
import {
  FakeBillingReadGateway,
  FakeBillingWriteGateway,
} from "@/modules/admin/billing/tests/unit/FakeBillingGateways";
import {
  FakeCatalogReadGateway,
  FakeCatalogWriteGateway,
} from "@/modules/admin/catalog/tests/unit/FakeCatalogGateways";
import { registerAdminInvalidations } from "@/modules/admin/config/adminCacheInvalidations";
import { registerAdminSuccesses } from "@/modules/admin/config/adminSuccesses";
import type { AdminDependencies } from "@/modules/admin/config/AdminDependencies";
import { FakeMetricsReadGateway } from "@/modules/admin/metrics/tests/unit/FakeMetricsReadGateway";
import {
  FakeAuthReadGateway,
  FakeAuthWriteGateway,
} from "@/modules/auth/tests/unit/FakeAuthGateways";
import {
  FakeAlertsReadGateway,
  FakeAlertsWriteGateway,
  FakePushDevice,
} from "@/modules/candidate/alerts/tests/unit/FakeAlertsGateways";
import {
  FakeApplicationsReadGateway,
  FakeApplicationsWriteGateway,
} from "@/modules/candidate/applications/tests/unit/FakeApplicationsGateways";
import type { CandidateDependencies } from "@/modules/candidate/config/CandidateDependencies";
import { FakeCreditsReadGateway } from "@/modules/candidate/credits/tests/unit/FakeCreditsReadGateway";
import { FakeCreditsWriteGateway } from "@/modules/candidate/credits/tests/unit/FakeCreditsWriteGateway";
import { FakeCvsReadGateway } from "@/modules/candidate/cvs/tests/unit/FakeCvsReadGateway";
import { FakeCvsWriteGateway } from "@/modules/candidate/cvs/tests/unit/FakeCvsWriteGateway";
import {
  FakeTailoredCvsReadGateway,
  FakeTailoredCvsWriteGateway,
} from "@/modules/candidate/cvs/tests/unit/FakeTailoredCvsGateways";
import { FakeDocumentsReadGateway } from "@/modules/candidate/documents/tests/unit/FakeDocumentsReadGateway";
import { FakeDocumentsWriteGateway } from "@/modules/candidate/documents/tests/unit/FakeDocumentsWriteGateway";
import {
  FakeCitiesReadGateway,
  FakeJobSearchesReadGateway,
  FakeJobSearchesWriteGateway,
} from "@/modules/candidate/job-searches/tests/unit/FakeJobSearchesGateways";
import { FakeOffersReadGateway } from "@/modules/candidate/offers/tests/unit/FakeOffersReadGateway";
import { FakeOffersWriteGateway } from "@/modules/candidate/offers/tests/unit/FakeOffersWriteGateway";
import {
  FakePortfolioReadGateway,
  FakePortfolioWriteGateway,
} from "@/modules/candidate/portfolio/tests/unit/FakePortfolioGateways";
import { FakeReferralReadGateway } from "@/modules/candidate/referral/tests/unit/FakeReferralReadGateway";
import {
  FakeSharingReadGateway,
  FakeSharingWriteGateway,
} from "@/modules/candidate/sharing/tests/unit/FakeSharingGateways";
import type { PublicDependencies } from "@/modules/public/config/PublicDependencies";
import { FakePublicPagesReadGateway } from "@/modules/public/pages/tests/unit/FakePublicPagesReadGateway";
import { FakePortfolioSiteReadGateway } from "@/modules/public/portfolio-site/tests/unit/FakePortfolioSiteReadGateway";
import type { SystemDependencies } from "@/modules/system/config/SystemDependencies";
import { FakeStatusReadGateway } from "@/modules/system/status/tests/unit/FakeStatusReadGateway";

type ModulesOverrides<T> = { [M in keyof T]?: Partial<T[M]> };

/** Les gateways à remplacer ; les autres sont des fakes neutres. */
export interface TestDependencies {
  /** L'affichage des annonces de succès ; muet par défaut. */
  announce?: Announce;
  admin?: ModulesOverrides<AdminDependencies>;
  auth?: Partial<AppDependencies["auth"]>;
  candidate?: ModulesOverrides<CandidateDependencies>;
  public?: ModulesOverrides<PublicDependencies>;
  system?: ModulesOverrides<SystemDependencies>;
}

/**
 * Store de test : même reducer, même cache RTK Query et mêmes invalidations
 * que l'application, sans persistance. Les gateways sont des fakes écrits à
 * la main (jamais de `vi.mock`).
 */
export function createTestStore(overrides: TestDependencies = {}) {
  const dependencies: AppDependencies = {
    admin: {
      accounts: {
        accountsReadGateway: new FakeAccountsReadGateway(),
        accountsWriteGateway: new FakeAccountsWriteGateway(),
        ...overrides.admin?.accounts,
      },
      ai: {
        aiReadGateway: new FakeAiReadGateway(),
        aiWriteGateway: new FakeAiWriteGateway(),
        ...overrides.admin?.ai,
      },
      billing: {
        billingReadGateway: new FakeBillingReadGateway(),
        billingWriteGateway: new FakeBillingWriteGateway(),
        ...overrides.admin?.billing,
      },
      catalog: {
        catalogReadGateway: new FakeCatalogReadGateway(),
        catalogWriteGateway: new FakeCatalogWriteGateway(),
        ...overrides.admin?.catalog,
      },
      audit: {
        auditReadGateway: new FakeAuditReadGateway(),
        ...overrides.admin?.audit,
      },
      metrics: {
        metricsReadGateway: new FakeMetricsReadGateway(),
        ...overrides.admin?.metrics,
      },
    },
    auth: {
      authReadGateway: new FakeAuthReadGateway(),
      authWriteGateway: new FakeAuthWriteGateway(),
      ...overrides.auth,
    },
    candidate: {
      alerts: {
        alertsReadGateway: new FakeAlertsReadGateway(),
        alertsWriteGateway: new FakeAlertsWriteGateway(),
        pushDevice: new FakePushDevice(),
        ...overrides.candidate?.alerts,
      },
      applications: {
        applicationsReadGateway: new FakeApplicationsReadGateway(),
        applicationsWriteGateway: new FakeApplicationsWriteGateway(),
        ...overrides.candidate?.applications,
      },
      credits: {
        creditsReadGateway: new FakeCreditsReadGateway(),
        creditsWriteGateway: new FakeCreditsWriteGateway(),
        ...overrides.candidate?.credits,
      },
      cvs: {
        cvsReadGateway: new FakeCvsReadGateway(),
        cvsWriteGateway: new FakeCvsWriteGateway(),
        tailoredCvsReadGateway: new FakeTailoredCvsReadGateway(),
        tailoredCvsWriteGateway: new FakeTailoredCvsWriteGateway(),
        ...overrides.candidate?.cvs,
      },
      documents: {
        documentsReadGateway: new FakeDocumentsReadGateway(),
        documentsWriteGateway: new FakeDocumentsWriteGateway(),
        ...overrides.candidate?.documents,
      },
      jobSearches: {
        citiesReadGateway: new FakeCitiesReadGateway(),
        jobSearchesReadGateway: new FakeJobSearchesReadGateway(),
        jobSearchesWriteGateway: new FakeJobSearchesWriteGateway(),
        ...overrides.candidate?.jobSearches,
      },
      offers: {
        offersReadGateway: new FakeOffersReadGateway(),
        offersWriteGateway: new FakeOffersWriteGateway(),
        ...overrides.candidate?.offers,
      },
      portfolio: {
        portfolioReadGateway: new FakePortfolioReadGateway(),
        portfolioWriteGateway: new FakePortfolioWriteGateway(),
        ...overrides.candidate?.portfolio,
      },
      referral: {
        referralReadGateway: new FakeReferralReadGateway(),
        ...overrides.candidate?.referral,
      },
      sharing: {
        sharingReadGateway: new FakeSharingReadGateway(),
        sharingWriteGateway: new FakeSharingWriteGateway(),
        ...overrides.candidate?.sharing,
      },
    },
    public: {
      pages: {
        publicPagesReadGateway: new FakePublicPagesReadGateway(),
        ...overrides.public?.pages,
      },
      portfolioSite: {
        portfolioSiteReadGateway: new FakePortfolioSiteReadGateway(),
        ...overrides.public?.portfolioSite,
      },
    },
    system: {
      status: {
        statusReadGateway: new FakeStatusReadGateway(),
        ...overrides.system?.status,
      },
    },
  };

  const listener = createListenerMiddleware();
  registerCacheInvalidations(listener.startListening as AppStartListening);
  registerAdminInvalidations(listener.startListening as AppStartListening);
  const announce = overrides.announce ?? (() => {});
  registerSuccessAnnouncements(
    listener.startListening as AppStartListening,
    announce,
  );
  registerAdminSuccesses(
    listener.startListening as AppStartListening,
    announce,
  );

  const store = configureStore({
    reducer: rootReducer,
    middleware: (getDefault) =>
      getDefault({ thunk: { extraArgument: dependencies } })
        .prepend(listener.middleware)
        .concat(api.middleware),
  });

  // Le store réel ajoute la persistance : on garde son type de dispatch pour les thunks.
  const dispatch = store.dispatch as unknown as AppDispatch;

  return { store, dispatch, dependencies };
}
