import { HttpCreditsReadGateway } from "../credits/infra/repo/read/HttpCreditsReadGateway";

import type { CandidateDependencies } from "./CandidateDependencies";

export const candidateExtraArgument: CandidateDependencies = {
  credits: {
    creditsReadGateway: new HttpCreditsReadGateway(),
  },
};
