import { HttpCreditsReadGateway } from "../credits/infra/repo/read/HttpCreditsReadGateway";
import { HttpCreditsWriteGateway } from "../credits/infra/repo/write/HttpCreditsWriteGateway";
import { HttpCvsReadGateway } from "../cvs/infra/repo/read/HttpCvsReadGateway";
import { HttpCvsWriteGateway } from "../cvs/infra/repo/write/HttpCvsWriteGateway";
import { HttpDocumentsReadGateway } from "../documents/infra/repo/read/HttpDocumentsReadGateway";
import { HttpDocumentsWriteGateway } from "../documents/infra/repo/write/HttpDocumentsWriteGateway";

import type { CandidateDependencies } from "./CandidateDependencies";

export const candidateExtraArgument: CandidateDependencies = {
  credits: {
    creditsReadGateway: new HttpCreditsReadGateway(),
    creditsWriteGateway: new HttpCreditsWriteGateway(),
  },
  cvs: {
    cvsReadGateway: new HttpCvsReadGateway(),
    cvsWriteGateway: new HttpCvsWriteGateway(),
  },
  documents: {
    documentsReadGateway: new HttpDocumentsReadGateway(),
    documentsWriteGateway: new HttpDocumentsWriteGateway(),
  },
};
