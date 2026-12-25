import { HttpProvider } from "@/infrastructure/http/HttpProvider";
import HttpException from "@/shared/exceptions/HttpException";

import type { PublicPagesReadGateway } from "../../../gateway/read/PublicPagesReadGateway";
import type { PublicPage } from "../../../models/PublicPage";
import { publicPagesApiRoutes } from "../api-routes/public-pages-api-routes";
import {
  PublicPagesFactory,
  type PublicPageApiDto,
} from "../factory/PublicPagesFactory";

export class HttpPublicPagesReadGateway
  extends HttpProvider
  implements PublicPagesReadGateway
{
  async getPublicPage(
    token: string,
    signal?: AbortSignal,
  ): Promise<PublicPage> {
    const dto = await this.getWithResult<PublicPageApiDto>({
      url: publicPagesApiRoutes.page(token),
      signal,
    });
    const page = PublicPagesFactory.fromApi(dto, token);
    if (!page) throw new HttpException({ status: 404, message: "" });
    return page;
  }
}
