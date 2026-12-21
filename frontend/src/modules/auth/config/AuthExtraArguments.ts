import { HttpAuthReadGateway } from "../infra/repo/read/HttpAuthReadGateway";
import { HttpAuthWriteGateway } from "../infra/repo/write/HttpAuthWriteGateway";

import type { AuthDependencies } from "./AuthDependencies";

export const authExtraArgument: AuthDependencies = {
  authReadGateway: new HttpAuthReadGateway(),
  authWriteGateway: new HttpAuthWriteGateway(),
};
