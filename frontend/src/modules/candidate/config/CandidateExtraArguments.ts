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
import { HttpOffersReadGateway } from "../offers/infra/repo/read/HttpOffersReadGateway";
import { HttpOffersWriteGateway } from "../offers/infra/repo/write/HttpOffersWriteGateway";

import type { CandidateDependencies } from "./CandidateDependencies";

export const candidateExtraArgument: CandidateDependencies = {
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
  offers: {
    offersReadGateway: new HttpOffersReadGateway(),
    offersWriteGateway: new HttpOffersWriteGateway(),
  },
};
