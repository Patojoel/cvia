import { configureStore, createListenerMiddleware } from "@reduxjs/toolkit";

import type { AppDependencies } from "@/app/config/dependencies";
import { api } from "@/app/store/api";
import { registerCacheInvalidations } from "@/app/store/cache-invalidations";
import type { AppDispatch } from "@/app/store/create-store";
import type { AppStartListening } from "@/app/store/listener";
import { rootReducer } from "@/app/store/root-reducer";
import {
  FakeAuthReadGateway,
  FakeAuthWriteGateway,
} from "@/modules/auth/tests/unit/FakeAuthGateways";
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
import { FakeOffersReadGateway } from "@/modules/candidate/offers/tests/unit/FakeOffersReadGateway";
import { FakeOffersWriteGateway } from "@/modules/candidate/offers/tests/unit/FakeOffersWriteGateway";
import type { SystemDependencies } from "@/modules/system/config/SystemDependencies";
import { FakeStatusReadGateway } from "@/modules/system/status/tests/unit/FakeStatusReadGateway";

type ModulesOverrides<T> = { [M in keyof T]?: Partial<T[M]> };

/** Les gateways à remplacer ; les autres sont des fakes neutres. */
export interface TestDependencies {
  auth?: Partial<AppDependencies["auth"]>;
  candidate?: ModulesOverrides<CandidateDependencies>;
  system?: ModulesOverrides<SystemDependencies>;
}

/**
 * Store de test : même reducer, même cache RTK Query et mêmes invalidations
 * que l'application, sans persistance. Les gateways sont des fakes écrits à
 * la main (jamais de `vi.mock`).
 */
export function createTestStore(overrides: TestDependencies = {}) {
  const dependencies: AppDependencies = {
    auth: {
      authReadGateway: new FakeAuthReadGateway(),
      authWriteGateway: new FakeAuthWriteGateway(),
      ...overrides.auth,
    },
    candidate: {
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
      offers: {
        offersReadGateway: new FakeOffersReadGateway(),
        offersWriteGateway: new FakeOffersWriteGateway(),
        ...overrides.candidate?.offers,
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
