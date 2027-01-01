import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { CatalogWriteGateway } from "../../../gateway/write/CatalogWriteGateway";
import type { ActivateSourceCommand } from "../../../usecases/activate-source/ActivateSourceCommand";
import type { ChangeSourceAccessCommand } from "../../../usecases/change-source-access/ChangeSourceAccessCommand";
import type { CheckSourceRobotsCommand } from "../../../usecases/check-source-robots/CheckSourceRobotsCommand";
import type { DiscardSourceCommand } from "../../../usecases/discard-source/DiscardSourceCommand";
import type { ImportJobSourcesCommand } from "../../../usecases/import-job-sources/ImportJobSourcesCommand";
import type { RemovePostingCommand } from "../../../usecases/remove-posting/RemovePostingCommand";
import type { ReopenSourceCommand } from "../../../usecases/reopen-source/ReopenSourceCommand";
import type { ReviewSourceTermsCommand } from "../../../usecases/review-source-terms/ReviewSourceTermsCommand";
import type { StopSourceCommand } from "../../../usecases/stop-source/StopSourceCommand";
import type { TrySourceCommand } from "../../../usecases/try-source/TrySourceCommand";
import { CATALOG_API_ROUTES } from "../api-routes/catalog-api-routes";
import {
  CatalogFactory,
  type ImportJobSourcesApiDto,
  type SourceRobotsApiDto,
} from "../factory/CatalogFactory";

export class HttpCatalogWriteGateway
  extends HttpProvider
  implements CatalogWriteGateway
{
  async importSources(command: ImportJobSourcesCommand) {
    const { added, known, withoutAddress } =
      await this.postFileWithResult<ImportJobSourcesApiDto>({
        url: CATALOG_API_ROUTES.imports(command.countryCode),
        data: CatalogFactory.toImportApi(command),
      });
    return { added, known, withoutAddress };
  }

  async changeAccess({ sourceId, version, access }: ChangeSourceAccessCommand) {
    await this.putWithResult<void>({
      url: CATALOG_API_ROUTES.access(sourceId),
      command: { version, ...access },
    });
  }

  async checkRobots({ sourceId }: CheckSourceRobotsCommand) {
    const dto = await this.postWithResult<SourceRobotsApiDto>({
      url: CATALOG_API_ROUTES.robotsCheck(sourceId),
      command: {},
    });
    return CatalogFactory.fromRobotsApi(dto);
  }

  async reviewTerms({ sourceId, version, terms }: ReviewSourceTermsCommand) {
    await this.putWithResult<void>({
      url: CATALOG_API_ROUTES.terms(sourceId),
      command: { version, ...terms },
    });
  }

  async discard({ sourceId, reason }: DiscardSourceCommand) {
    await this.postWithResult<void>({
      url: CATALOG_API_ROUTES.discard(sourceId),
      command: { reason },
    });
  }

  async reopen({ sourceId, writtenAgreement }: ReopenSourceCommand) {
    await this.postWithResult<void>({
      url: CATALOG_API_ROUTES.reopen(sourceId),
      command: { writtenAgreement },
    });
  }

  async trySource({ sourceId, idempotencyKey }: TrySourceCommand) {
    await this.postWithResult<void>({
      url: CATALOG_API_ROUTES.trials(sourceId),
      command: {},
      idempotencyKey,
    });
  }

  async activate({ sourceId }: ActivateSourceCommand) {
    await this.postWithResult<void>({
      url: CATALOG_API_ROUTES.activate(sourceId),
      command: {},
    });
  }

  async stop({ sourceId, reason }: StopSourceCommand) {
    await this.postWithResult<void>({
      url: CATALOG_API_ROUTES.stop(sourceId),
      command: { reason },
    });
  }

  async removePosting({ postingId, reason }: RemovePostingCommand) {
    await this.postWithResult<void>({
      url: CATALOG_API_ROUTES.removePosting(postingId),
      command: { reason },
    });
  }
}
