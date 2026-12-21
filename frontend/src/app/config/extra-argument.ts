import { authExtraArgument } from "@/modules/auth/config/AuthExtraArguments";
import { systemExtraArgument } from "@/modules/system/config/SystemExtraArguments";

import type { AppDependencies } from "./dependencies";

export const extraArgument: AppDependencies = {
  auth: authExtraArgument,
  system: systemExtraArgument,
};
