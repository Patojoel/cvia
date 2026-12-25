import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { SharingWriteGateway } from "../../../gateway/write/SharingWriteGateway";
import type { ClosePublicLinkCommand } from "../../../usecases/close-public-link/ClosePublicLinkCommand";
import type { SavePublicLinkCommand } from "../../../usecases/save-public-link/SavePublicLinkCommand";
import type { SavePublicLinkResponse } from "../../../usecases/save-public-link/SavePublicLinkResponse";
import { sharingApiRoutes } from "../api-routes/sharing-api-routes";
import {
  SharingFactory,
  type SavePublicLinkApiDto,
  type SavePublicLinkApiRequest,
} from "../factory/SharingFactory";

export class HttpSharingWriteGateway
  extends HttpProvider
  implements SharingWriteGateway
{
  savePublicLink(
    command: SavePublicLinkCommand,
  ): Promise<SavePublicLinkResponse> {
    return this.putWithResult<SavePublicLinkApiDto, SavePublicLinkApiRequest>({
      url: sharingApiRoutes.one(command.linkId),
      command: SharingFactory.toSaveApi(command),
    });
  }

  closePublicLink(command: ClosePublicLinkCommand): Promise<void> {
    return this.deleteWithResult({
      url: sharingApiRoutes.one(command.linkId),
    });
  }
}
