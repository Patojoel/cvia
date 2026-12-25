import type { AiReadGateway } from "../../gateway/read/AiReadGateway";
import type { AiWriteGateway } from "../../gateway/write/AiWriteGateway";
import type { AiCosts, AiCostsQuery } from "../../models/AiCosts";
import type { PromptFamily } from "../../models/PromptFamily";
import type { ActivatePromptVersionCommand } from "../../usecases/activate-prompt-version/ActivatePromptVersionCommand";

const NOTHING = {
  calls: 0,
  actions: 0,
  actionsWithKnownCost: 0,
  knownCostUsdMicros: 0,
  unknownCostCalls: 0,
  failedCalls: 0,
};

export class FakeAiReadGateway implements AiReadGateway {
  costs: AiCosts = {
    lines: [],
    totals: NOTHING,
    revenue: [],
    costToRevenueRatio: null,
  };
  prompts: PromptFamily[] = [];
  costQueries: AiCostsQuery[] = [];
  promptReads = 0;

  async getAiCosts(query: AiCostsQuery) {
    this.costQueries.push(query);
    return this.costs;
  }

  async listPrompts() {
    this.promptReads += 1;
    return this.prompts;
  }
}

export class FakeAiWriteGateway implements AiWriteGateway {
  commands: ActivatePromptVersionCommand[] = [];
  failure: Error | null = null;

  async activatePromptVersion(command: ActivatePromptVersionCommand) {
    this.commands.push(command);
    if (this.failure) throw this.failure;
  }
}
