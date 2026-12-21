import { HttpCreditsReadGateway } from "../credits/infra/repo/read/HttpCreditsReadGateway";
import { HttpCreditsWriteGateway } from "../credits/infra/repo/write/HttpCreditsWriteGateway";

import type { CandidateDependencies } from "./CandidateDependencies";

export const candidateExtraArgument: CandidateDependencies = {
  credits: {
    creditsReadGateway: new HttpCreditsReadGateway(),
    creditsWriteGateway: new HttpCreditsWriteGateway(),
  },
};
