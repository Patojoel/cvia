import type { CreditsReadGateway } from "../credits/gateway/read/CreditsReadGateway";

export interface CandidateDependencies {
  credits: {
    creditsReadGateway: CreditsReadGateway;
  };
}
