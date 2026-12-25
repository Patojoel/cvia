import type { ActivatePromptVersionCommand } from "../../usecases/activate-prompt-version/ActivatePromptVersionCommand";

export interface AiWriteGateway {
  activatePromptVersion(command: ActivatePromptVersionCommand): Promise<void>;
}
