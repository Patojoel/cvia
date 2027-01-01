import type { ActivateSourceCommand } from "../../usecases/activate-source/ActivateSourceCommand";
import type { ChangeSourceAccessCommand } from "../../usecases/change-source-access/ChangeSourceAccessCommand";
import type { CheckSourceRobotsCommand } from "../../usecases/check-source-robots/CheckSourceRobotsCommand";
import type { CheckSourceRobotsResponse } from "../../usecases/check-source-robots/CheckSourceRobotsResponse";
import type { DiscardSourceCommand } from "../../usecases/discard-source/DiscardSourceCommand";
import type { ImportJobSourcesCommand } from "../../usecases/import-job-sources/ImportJobSourcesCommand";
import type { ImportJobSourcesResponse } from "../../usecases/import-job-sources/ImportJobSourcesResponse";
import type { RemovePostingCommand } from "../../usecases/remove-posting/RemovePostingCommand";
import type { ReopenSourceCommand } from "../../usecases/reopen-source/ReopenSourceCommand";
import type { ReviewSourceTermsCommand } from "../../usecases/review-source-terms/ReviewSourceTermsCommand";
import type { StopSourceCommand } from "../../usecases/stop-source/StopSourceCommand";
import type { TrySourceCommand } from "../../usecases/try-source/TrySourceCommand";

export interface CatalogWriteGateway {
  importSources(
    command: ImportJobSourcesCommand,
  ): Promise<ImportJobSourcesResponse>;
  changeAccess(command: ChangeSourceAccessCommand): Promise<void>;
  checkRobots(
    command: CheckSourceRobotsCommand,
  ): Promise<CheckSourceRobotsResponse>;
  reviewTerms(command: ReviewSourceTermsCommand): Promise<void>;
  discard(command: DiscardSourceCommand): Promise<void>;
  reopen(command: ReopenSourceCommand): Promise<void>;
  trySource(command: TrySourceCommand): Promise<void>;
  activate(command: ActivateSourceCommand): Promise<void>;
  stop(command: StopSourceCommand): Promise<void>;
  removePosting(command: RemovePostingCommand): Promise<void>;
}
