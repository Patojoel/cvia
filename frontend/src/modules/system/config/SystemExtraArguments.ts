import { HttpStatusReadGateway } from "../status/infra/repo/read/HttpStatusReadGateway";

import type { SystemDependencies } from "./SystemDependencies";

export const systemExtraArgument: SystemDependencies = {
  status: {
    statusReadGateway: new HttpStatusReadGateway(),
  },
};
