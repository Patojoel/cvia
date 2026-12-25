import type { PageRef } from "../../models/PublicLink";

/** UC-100 : ouvrir un lien, ou changer ce qu'il montre ; l'id vient du front (UUID v7). */
export interface SavePublicLinkCommand extends PageRef {
  linkId: string;
  showsPhone: boolean;
}
