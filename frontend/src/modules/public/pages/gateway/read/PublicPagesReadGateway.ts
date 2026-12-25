import type { PublicPage } from "../../models/PublicPage";

export interface PublicPagesReadGateway {
  getPublicPage(token: string, signal?: AbortSignal): Promise<PublicPage>;
}
