import type { PublicLink } from "../../models/PublicLink";

export interface SharingReadGateway {
  listMyPublicLinks(signal?: AbortSignal): Promise<PublicLink[]>;
}
