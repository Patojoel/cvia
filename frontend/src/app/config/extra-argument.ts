import { adminExtraArgument } from "@/modules/admin/config/AdminExtraArguments";
import { authExtraArgument } from "@/modules/auth/config/AuthExtraArguments";
import { candidateExtraArgument } from "@/modules/candidate/config/CandidateExtraArguments";
import { publicExtraArgument } from "@/modules/public/config/PublicExtraArguments";
import { systemExtraArgument } from "@/modules/system/config/SystemExtraArguments";

import type { AppDependencies } from "./dependencies";

export const extraArgument: AppDependencies = {
  admin: adminExtraArgument,
  auth: authExtraArgument,
  candidate: candidateExtraArgument,
  public: publicExtraArgument,
  system: systemExtraArgument,
};
