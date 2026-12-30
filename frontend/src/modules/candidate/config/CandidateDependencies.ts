import type { PushDevice } from "../alerts/gateway/device/PushDevice";
import type { AlertsReadGateway } from "../alerts/gateway/read/AlertsReadGateway";
import type { AlertsWriteGateway } from "../alerts/gateway/write/AlertsWriteGateway";
import type { ApplicationsReadGateway } from "../applications/gateway/read/ApplicationsReadGateway";
import type { ApplicationsWriteGateway } from "../applications/gateway/write/ApplicationsWriteGateway";
import type { CreditsReadGateway } from "../credits/gateway/read/CreditsReadGateway";
import type { CreditsWriteGateway } from "../credits/gateway/write/CreditsWriteGateway";
import type { CvsReadGateway } from "../cvs/gateway/read/CvsReadGateway";
import type { CvsWriteGateway } from "../cvs/gateway/write/CvsWriteGateway";
import type { TailoredCvsReadGateway } from "../cvs/gateway/read/TailoredCvsReadGateway";
import type { TailoredCvsWriteGateway } from "../cvs/gateway/write/TailoredCvsWriteGateway";
import type { DocumentsReadGateway } from "../documents/gateway/read/DocumentsReadGateway";
import type { DocumentsWriteGateway } from "../documents/gateway/write/DocumentsWriteGateway";
import type { CitiesReadGateway } from "../job-searches/gateway/read/CitiesReadGateway";
import type { JobSearchesReadGateway } from "../job-searches/gateway/read/JobSearchesReadGateway";
import type { JobSearchesWriteGateway } from "../job-searches/gateway/write/JobSearchesWriteGateway";
import type { OffersReadGateway } from "../offers/gateway/read/OffersReadGateway";
import type { OffersWriteGateway } from "../offers/gateway/write/OffersWriteGateway";
import type { PortfolioReadGateway } from "../portfolio/gateway/read/PortfolioReadGateway";
import type { PortfolioWriteGateway } from "../portfolio/gateway/write/PortfolioWriteGateway";
import type { ReferralReadGateway } from "../referral/gateway/read/ReferralReadGateway";
import type { SharingReadGateway } from "../sharing/gateway/read/SharingReadGateway";
import type { SharingWriteGateway } from "../sharing/gateway/write/SharingWriteGateway";

export interface CandidateDependencies {
  alerts: {
    alertsReadGateway: AlertsReadGateway;
    alertsWriteGateway: AlertsWriteGateway;
    /** Le navigateur : autorisation et abonnement aux notifications. */
    pushDevice: PushDevice;
  };
  applications: {
    applicationsReadGateway: ApplicationsReadGateway;
    applicationsWriteGateway: ApplicationsWriteGateway;
  };
  credits: {
    creditsReadGateway: CreditsReadGateway;
    creditsWriteGateway: CreditsWriteGateway;
  };
  cvs: {
    cvsReadGateway: CvsReadGateway;
    cvsWriteGateway: CvsWriteGateway;
    tailoredCvsReadGateway: TailoredCvsReadGateway;
    tailoredCvsWriteGateway: TailoredCvsWriteGateway;
  };
  documents: {
    documentsReadGateway: DocumentsReadGateway;
    documentsWriteGateway: DocumentsWriteGateway;
  };
  jobSearches: {
    citiesReadGateway: CitiesReadGateway;
    jobSearchesReadGateway: JobSearchesReadGateway;
    jobSearchesWriteGateway: JobSearchesWriteGateway;
  };
  offers: {
    offersReadGateway: OffersReadGateway;
    offersWriteGateway: OffersWriteGateway;
  };
  portfolio: {
    portfolioReadGateway: PortfolioReadGateway;
    portfolioWriteGateway: PortfolioWriteGateway;
  };
  referral: {
    referralReadGateway: ReferralReadGateway;
  };
  sharing: {
    sharingReadGateway: SharingReadGateway;
    sharingWriteGateway: SharingWriteGateway;
  };
}
