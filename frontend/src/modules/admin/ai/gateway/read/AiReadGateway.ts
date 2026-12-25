import type { AiCosts, AiCostsQuery } from "../../models/AiCosts";
import type { PromptFamily } from "../../models/PromptFamily";

export interface AiReadGateway {
  getAiCosts(query: AiCostsQuery, signal?: AbortSignal): Promise<AiCosts>;
  listPrompts(signal?: AbortSignal): Promise<PromptFamily[]>;
}
