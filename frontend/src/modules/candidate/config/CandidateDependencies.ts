import type { CreditsReadGateway } from "../credits/gateway/read/CreditsReadGateway";
import type { CreditsWriteGateway } from "../credits/gateway/write/CreditsWriteGateway";
import type { CvsReadGateway } from "../cvs/gateway/read/CvsReadGateway";
import type { CvsWriteGateway } from "../cvs/gateway/write/CvsWriteGateway";
import type { DocumentsReadGateway } from "../documents/gateway/read/DocumentsReadGateway";
import type { DocumentsWriteGateway } from "../documents/gateway/write/DocumentsWriteGateway";

export interface CandidateDependencies {
  credits: {
    creditsReadGateway: CreditsReadGateway;
    creditsWriteGateway: CreditsWriteGateway;
  };
  cvs: {
    cvsReadGateway: CvsReadGateway;
    cvsWriteGateway: CvsWriteGateway;
  };
  documents: {
    documentsReadGateway: DocumentsReadGateway;
    documentsWriteGateway: DocumentsWriteGateway;
  };
}
