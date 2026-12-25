import { lazyGateway } from "@/shared/utils/lazyGateway";

import type { PublicPagesReadGateway } from "../pages/gateway/read/PublicPagesReadGateway";
import type { PublicDependencies } from "./PublicDependencies";

export const publicExtraArgument: PublicDependencies = {
  pages: {
    publicPagesReadGateway: lazyGateway<PublicPagesReadGateway>(
      async () =>
        new (
          await import("../pages/infra/repo/read/HttpPublicPagesReadGateway")
        ).HttpPublicPagesReadGateway(),
    ),
  },
};
