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
import type { OffersReadGateway } from "../offers/gateway/read/OffersReadGateway";
import type { OffersWriteGateway } from "../offers/gateway/write/OffersWriteGateway";

export interface CandidateDependencies {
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
  offers: {
    offersReadGateway: OffersReadGateway;
    offersWriteGateway: OffersWriteGateway;
  };
}
