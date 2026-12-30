import { BrowserPushDevice } from "../alerts/infra/push/BrowserPushDevice";
// Écriture chargée d'emblée : la déconnexion ne doit pas attendre un fichier.
import { HttpAlertsWriteGateway } from "../alerts/infra/repo/write/HttpAlertsWriteGateway";
import { HttpApplicationsReadGateway } from "../applications/infra/repo/read/HttpApplicationsReadGateway";
import { HttpApplicationsWriteGateway } from "../applications/infra/repo/write/HttpApplicationsWriteGateway";
import { HttpCreditsReadGateway } from "../credits/infra/repo/read/HttpCreditsReadGateway";
import { HttpCreditsWriteGateway } from "../credits/infra/repo/write/HttpCreditsWriteGateway";
import { HttpCvsReadGateway } from "../cvs/infra/repo/read/HttpCvsReadGateway";
import { HttpCvsWriteGateway } from "../cvs/infra/repo/write/HttpCvsWriteGateway";
import { HttpTailoredCvsReadGateway } from "../cvs/infra/repo/read/HttpTailoredCvsReadGateway";
import { HttpTailoredCvsWriteGateway } from "../cvs/infra/repo/write/HttpTailoredCvsWriteGateway";
import { HttpDocumentsReadGateway } from "../documents/infra/repo/read/HttpDocumentsReadGateway";
import { HttpDocumentsWriteGateway } from "../documents/infra/repo/write/HttpDocumentsWriteGateway";
import { HttpCitiesReadGateway } from "../job-searches/infra/repo/read/HttpCitiesReadGateway";
import { HttpJobSearchesReadGateway } from "../job-searches/infra/repo/read/HttpJobSearchesReadGateway";
import { HttpJobSearchesWriteGateway } from "../job-searches/infra/repo/write/HttpJobSearchesWriteGateway";
import { HttpOffersReadGateway } from "../offers/infra/repo/read/HttpOffersReadGateway";
import { HttpOffersWriteGateway } from "../offers/infra/repo/write/HttpOffersWriteGateway";

import type { AlertsReadGateway } from "../alerts/gateway/read/AlertsReadGateway";
import type { PortfolioReadGateway } from "../portfolio/gateway/read/PortfolioReadGateway";
import type { PortfolioWriteGateway } from "../portfolio/gateway/write/PortfolioWriteGateway";
import type { ReferralReadGateway } from "../referral/gateway/read/ReferralReadGateway";
import type { SharingReadGateway } from "../sharing/gateway/read/SharingReadGateway";
import type { SharingWriteGateway } from "../sharing/gateway/write/SharingWriteGateway";
import { lazyGateway } from "@/shared/utils/lazyGateway";

import type { CandidateDependencies } from "./CandidateDependencies";

export const candidateExtraArgument: CandidateDependencies = {
  alerts: {
    alertsReadGateway: lazyGateway<AlertsReadGateway>(
      async () =>
        new (
          await import("../alerts/infra/repo/read/HttpAlertsReadGateway")
        ).HttpAlertsReadGateway(),
    ),
    alertsWriteGateway: new HttpAlertsWriteGateway(),
    pushDevice: new BrowserPushDevice(),
  },
  applications: {
    applicationsReadGateway: new HttpApplicationsReadGateway(),
    applicationsWriteGateway: new HttpApplicationsWriteGateway(),
  },
  credits: {
    creditsReadGateway: new HttpCreditsReadGateway(),
    creditsWriteGateway: new HttpCreditsWriteGateway(),
  },
  cvs: {
    cvsReadGateway: new HttpCvsReadGateway(),
    cvsWriteGateway: new HttpCvsWriteGateway(),
    tailoredCvsReadGateway: new HttpTailoredCvsReadGateway(),
    tailoredCvsWriteGateway: new HttpTailoredCvsWriteGateway(),
  },
  documents: {
    documentsReadGateway: new HttpDocumentsReadGateway(),
    documentsWriteGateway: new HttpDocumentsWriteGateway(),
  },
  jobSearches: {
    citiesReadGateway: new HttpCitiesReadGateway(),
    jobSearchesReadGateway: new HttpJobSearchesReadGateway(),
    jobSearchesWriteGateway: new HttpJobSearchesWriteGateway(),
  },
  offers: {
    offersReadGateway: new HttpOffersReadGateway(),
    offersWriteGateway: new HttpOffersWriteGateway(),
  },
  // Téléchargés au premier appel : ces écrans ne pèsent pas sur le premier chargement.
  portfolio: {
    portfolioReadGateway: lazyGateway<PortfolioReadGateway>(
      async () =>
        new (
          await import("../portfolio/infra/repo/read/HttpPortfolioReadGateway")
        ).HttpPortfolioReadGateway(),
    ),
    portfolioWriteGateway: lazyGateway<PortfolioWriteGateway>(
      async () =>
        new (
          await import("../portfolio/infra/repo/write/HttpPortfolioWriteGateway")
        ).HttpPortfolioWriteGateway(),
    ),
  },
  referral: {
    referralReadGateway: lazyGateway<ReferralReadGateway>(
      async () =>
        new (
          await import("../referral/infra/repo/read/HttpReferralReadGateway")
        ).HttpReferralReadGateway(),
    ),
  },
  sharing: {
    sharingReadGateway: lazyGateway<SharingReadGateway>(
      async () =>
        new (
          await import("../sharing/infra/repo/read/HttpSharingReadGateway")
        ).HttpSharingReadGateway(),
    ),
    sharingWriteGateway: lazyGateway<SharingWriteGateway>(
      async () =>
        new (
          await import("../sharing/infra/repo/write/HttpSharingWriteGateway")
        ).HttpSharingWriteGateway(),
    ),
  },
};
