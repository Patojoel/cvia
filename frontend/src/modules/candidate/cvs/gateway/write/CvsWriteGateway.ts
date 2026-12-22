import type { CompleteCvDraftCommand } from "../../usecases/complete-cv-draft/CompleteCvDraftCommand";
import type { AiJobStartedResponse } from "../../usecases/complete-cv-draft/AiJobStartedResponse";
import type { ConfirmCvImportCommand } from "../../usecases/confirm-cv-import/ConfirmCvImportCommand";
import type { EditGlobalCvCommand } from "../../usecases/edit-global-cv/EditGlobalCvCommand";
import type { EditGlobalCvResponse } from "../../usecases/edit-global-cv/EditGlobalCvResponse";
import type { RequestCvImprovementCommand } from "../../usecases/request-cv-improvement/RequestCvImprovementCommand";
import type { RequestCvImprovementResponse } from "../../usecases/request-cv-improvement/RequestCvImprovementResponse";
import type { RewriteTextCommand } from "../../usecases/rewrite-text/RewriteTextCommand";
import type { SaveCvDraftCommand } from "../../usecases/save-cv-draft/SaveCvDraftCommand";
import type { StartCvImportCommand } from "../../usecases/start-cv-import/StartCvImportCommand";
import type { TranscribeAudioCommand } from "../../usecases/transcribe-audio/TranscribeAudioCommand";

/** Port d'écriture du module CV : `HttpCvsWriteGateway`, ou un fake en test. */
export interface CvsWriteGateway {
  saveCvDraft(command: SaveCvDraftCommand): Promise<void>;
  /** UC-031 : 3 crédits, `Idempotency-Key`. */
  completeCvDraft(
    command: CompleteCvDraftCommand,
  ): Promise<AiJobStartedResponse>;
  rewriteText(command: RewriteTextCommand): Promise<string[]>;
  transcribeAudio(command: TranscribeAudioCommand): Promise<string>;
  /** UC-034 : 3 crédits, `Idempotency-Key`. */
  startCvImport(command: StartCvImportCommand): Promise<AiJobStartedResponse>;
  confirmCvImport(command: ConfirmCvImportCommand): Promise<void>;
  editGlobalCv(command: EditGlobalCvCommand): Promise<EditGlobalCvResponse>;
  /** UC-037 : le CV global, sa photo, son brouillon et sa mise en page. */
  deleteGlobalCv(): Promise<void>;
  /** UC-047 : 1 ou 2 crédits, `Idempotency-Key`. */
  requestCvImprovement(
    command: RequestCvImprovementCommand,
  ): Promise<RequestCvImprovementResponse>;
}
