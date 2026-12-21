import { authExtraArgument } from "@/modules/auth/config/AuthExtraArguments";
import { candidateExtraArgument } from "@/modules/candidate/config/CandidateExtraArguments";
import { systemExtraArgument } from "@/modules/system/config/SystemExtraArguments";

import type { AppDependencies } from "./dependencies";

export const extraArgument: AppDependencies = {
  auth: authExtraArgument,
  candidate: candidateExtraArgument,
  system: systemExtraArgument,
};
