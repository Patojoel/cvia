import type { PublicPagesReadGateway } from "../pages/gateway/read/PublicPagesReadGateway";

export interface PublicDependencies {
  pages: {
    publicPagesReadGateway: PublicPagesReadGateway;
  };
}
