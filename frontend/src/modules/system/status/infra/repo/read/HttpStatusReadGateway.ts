import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { StatusReadGateway } from "../../../gateway/read/StatusReadGateway";
import type { GetApiStatusResponse } from "../../../usecases/get/GetApiStatusResponse";
import { statusApiRoutes } from "../api-routes/status-api-routes";
import { StatusFactory } from "../factory/StatusFactory";

export class HttpStatusReadGateway
  extends HttpProvider
  implements StatusReadGateway
{
  async getStatus(signal?: AbortSignal): Promise<GetApiStatusResponse> {
    const body = await this.getTextWithResult({
      url: statusApiRoutes.health,
      signal,
    });

    return StatusFactory.fromHealth(body, new Date());
  }
}
