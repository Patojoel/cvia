import type { ClosePublicLinkCommand } from "../../usecases/close-public-link/ClosePublicLinkCommand";
import type { SavePublicLinkCommand } from "../../usecases/save-public-link/SavePublicLinkCommand";
import type { SavePublicLinkResponse } from "../../usecases/save-public-link/SavePublicLinkResponse";

export interface SharingWriteGateway {
  savePublicLink(
    command: SavePublicLinkCommand,
  ): Promise<SavePublicLinkResponse>;
  closePublicLink(command: ClosePublicLinkCommand): Promise<void>;
}
