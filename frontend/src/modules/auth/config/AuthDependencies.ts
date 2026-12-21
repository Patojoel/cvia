import type { AuthReadGateway } from "../gateway/read/AuthReadGateway";
import type { AuthWriteGateway } from "../gateway/write/AuthWriteGateway";

export interface AuthDependencies {
  authReadGateway: AuthReadGateway;
  authWriteGateway: AuthWriteGateway;
}
