import type { AdjustCreditsCommand } from "../../usecases/adjust-credits/AdjustCreditsCommand";
import type { AdjustCreditsResponse } from "../../usecases/adjust-credits/AdjustCreditsResponse";

export interface AccountsWriteGateway {
  adjustCredits(command: AdjustCreditsCommand): Promise<AdjustCreditsResponse>;
}
