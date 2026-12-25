import type { components } from "@/shared/api/openapi";

import type { PublicLink } from "../../../models/PublicLink";
import type { SavePublicLinkCommand } from "../../../usecases/save-public-link/SavePublicLinkCommand";

type Schemas = components["schemas"];
export type PublicLinkApiDto = Schemas["PublicLinkReadModel"];
export type SavePublicLinkApiRequest = Schemas["SavePublicLinkRequest"];
export type SavePublicLinkApiDto = Schemas["SavePublicLinkResponse"];

/** Toutes les conversions du module. */
export const SharingFactory = {
  /** Un type de page inconnu de ce front est ignoré. */
  listFromApi: (dtos: PublicLinkApiDto[]): PublicLink[] =>
    dtos.flatMap((dto) =>
      dto.kind === "cv" || dto.kind === "portfolio"
        ? [
            {
              id: dto.id,
              kind: dto.kind,
              tailoredCvId: dto.tailoredCvId,
              token: dto.token,
              showsPhone: dto.showsPhone,
            },
          ]
        : [],
    ),

  toSaveApi: (command: SavePublicLinkCommand): SavePublicLinkApiRequest => ({
    kind: command.kind,
    tailoredCvId: command.tailoredCvId,
    showsPhone: command.showsPhone,
  }),
};
