import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AiReadGateway } from "../../../gateway/read/AiReadGateway";
import type { AiCostsQuery } from "../../../models/AiCosts";
import { AI_API_ROUTES } from "../api-routes/ai-api-routes";
import {
  AiFactory,
  type AiCostsApiDto,
  type PromptsApiDto,
} from "../factory/AiFactory";

export class HttpAiReadGateway extends HttpProvider implements AiReadGateway {
  async getAiCosts(query: AiCostsQuery, signal?: AbortSignal) {
    const dto = await this.getWithResult<AiCostsApiDto>({
      url: AI_API_ROUTES.costs(AiFactory.toCostsApi(query, new Date())),
      signal,
    });
    return AiFactory.fromCostsApi(dto);
  }

  async listPrompts(signal?: AbortSignal) {
    const dto = await this.getWithResult<PromptsApiDto>({
      url: AI_API_ROUTES.prompts,
      signal,
    });
    return AiFactory.fromPromptsApi(dto);
  }
}
