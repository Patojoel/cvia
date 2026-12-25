import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AiWriteGateway } from "../../../gateway/write/AiWriteGateway";
import type { ActivatePromptVersionCommand } from "../../../usecases/activate-prompt-version/ActivatePromptVersionCommand";
import { AI_API_ROUTES } from "../api-routes/ai-api-routes";
import { AiFactory } from "../factory/AiFactory";

export class HttpAiWriteGateway extends HttpProvider implements AiWriteGateway {
  activatePromptVersion(command: ActivatePromptVersionCommand) {
    return this.putWithResult<void>({
      url: AI_API_ROUTES.activeVersion(command.prompt),
      command: AiFactory.toActivateApi(command),
    });
  }
}
