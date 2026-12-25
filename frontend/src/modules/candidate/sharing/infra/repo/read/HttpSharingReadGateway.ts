import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { SharingReadGateway } from "../../../gateway/read/SharingReadGateway";
import type { PublicLink } from "../../../models/PublicLink";
import { sharingApiRoutes } from "../api-routes/sharing-api-routes";
import {
  SharingFactory,
  type PublicLinkApiDto,
} from "../factory/SharingFactory";

export class HttpSharingReadGateway
  extends HttpProvider
  implements SharingReadGateway
{
  async listMyPublicLinks(signal?: AbortSignal): Promise<PublicLink[]> {
    const dtos = await this.getWithResult<PublicLinkApiDto[]>({
      url: sharingApiRoutes.mine,
      signal,
    });
    return SharingFactory.listFromApi(dtos);
  }
}
