import type { CreateGlobalCvCommand } from "../../usecases/create-global-cv/CreateGlobalCvCommand";
import type { EditGlobalCvCommand } from "../../usecases/edit-global-cv/EditGlobalCvCommand";
import type { EditGlobalCvResponse } from "../../usecases/edit-global-cv/EditGlobalCvResponse";
import type { RequestCvImprovementCommand } from "../../usecases/request-cv-improvement/RequestCvImprovementCommand";
import type { RequestCvImprovementResponse } from "../../usecases/request-cv-improvement/RequestCvImprovementResponse";
import type { RequestGlobalCvScoreResponse } from "../../usecases/request-global-cv-score/RequestGlobalCvScoreResponse";
import type { RewriteTextCommand } from "../../usecases/rewrite-text/RewriteTextCommand";
import type { SaveCvDraftCommand } from "../../usecases/save-cv-draft/SaveCvDraftCommand";
import type { AiJobStartedResponse } from "../../usecases/start-cv-import/AiJobStartedResponse";
import type { StartCvImportCommand } from "../../usecases/start-cv-import/StartCvImportCommand";
import type { TranscribeAudioCommand } from "../../usecases/transcribe-audio/TranscribeAudioCommand";

/** Port d'écriture du module CV : `HttpCvsWriteGateway`, ou un fake en test. */
export interface CvsWriteGateway {
  /** UC-095 : gratuit, limité par jour. */
  requestGlobalCvScore(): Promise<RequestGlobalCvScoreResponse>;
  saveCvDraft(command: SaveCvDraftCommand): Promise<void>;
  /** UC-038 : gratuit, sans IA ; l'id vient du front. */
  createGlobalCv(command: CreateGlobalCvCommand): Promise<void>;
  rewriteText(command: RewriteTextCommand): Promise<string[]>;
  transcribeAudio(command: TranscribeAudioCommand): Promise<string>;
  /** UC-034 : 3 crédits, `Idempotency-Key`. */
  startCvImport(command: StartCvImportCommand): Promise<AiJobStartedResponse>;
  editGlobalCv(command: EditGlobalCvCommand): Promise<EditGlobalCvResponse>;
  /** UC-037 : le CV global, sa photo et sa mise en page ; l'identité reste (UC-038 R12). */
  deleteGlobalCv(): Promise<void>;
  /** UC-047 : 1 ou 2 crédits, `Idempotency-Key`. */
  requestCvImprovement(
    command: RequestCvImprovementCommand,
  ): Promise<RequestCvImprovementResponse>;
}
