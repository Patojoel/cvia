import type { StatusReadGateway } from "../status/gateway/read/StatusReadGateway";

export interface SystemDependencies {
  status: {
    statusReadGateway: StatusReadGateway;
  };
}
