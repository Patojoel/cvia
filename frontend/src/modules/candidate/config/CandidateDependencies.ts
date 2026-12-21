import type { CreditsReadGateway } from "../credits/gateway/read/CreditsReadGateway";
import type { CreditsWriteGateway } from "../credits/gateway/write/CreditsWriteGateway";

export interface CandidateDependencies {
  credits: {
    creditsReadGateway: CreditsReadGateway;
    creditsWriteGateway: CreditsWriteGateway;
  };
}
