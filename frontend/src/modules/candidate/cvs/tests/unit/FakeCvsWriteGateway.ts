import type { CvsWriteGateway } from "../../gateway/write/CvsWriteGateway";
import type { AiJobStartedResponse } from "../../usecases/complete-cv-draft/AiJobStartedResponse";
import type { CompleteCvDraftCommand } from "../../usecases/complete-cv-draft/CompleteCvDraftCommand";
import type { ConfirmCvImportCommand } from "../../usecases/confirm-cv-import/ConfirmCvImportCommand";
import type { EditGlobalCvCommand } from "../../usecases/edit-global-cv/EditGlobalCvCommand";
import type { EditGlobalCvResponse } from "../../usecases/edit-global-cv/EditGlobalCvResponse";
import type { RequestCvImprovementCommand } from "../../usecases/request-cv-improvement/RequestCvImprovementCommand";
import type { RequestCvImprovementResponse } from "../../usecases/request-cv-improvement/RequestCvImprovementResponse";
import type { RewriteTextCommand } from "../../usecases/rewrite-text/RewriteTextCommand";
import type { SaveCvDraftCommand } from "../../usecases/save-cv-draft/SaveCvDraftCommand";
import type { StartCvImportCommand } from "../../usecases/start-cv-import/StartCvImportCommand";
import type { TranscribeAudioCommand } from "../../usecases/transcribe-audio/TranscribeAudioCommand";

/** Fake écrit à la main : garde les commandes reçues, réponses réglables. */
export class FakeCvsWriteGateway implements CvsWriteGateway {
  savedDrafts: SaveCvDraftCommand[] = [];
  completed: CompleteCvDraftCommand[] = [];
  imports: StartCvImportCommand[] = [];
  confirmed: ConfirmCvImportCommand[] = [];
  edits: EditGlobalCvCommand[] = [];
  deletions = 0;
  rewrites: RewriteTextCommand[] = [];
  transcriptions: TranscribeAudioCommand[] = [];
  improvements: RequestCvImprovementCommand[] = [];

  completeAnswer: () => Promise<AiJobStartedResponse> = async () => ({
    jobId: "job-1",
  });
  editAnswer: (command: EditGlobalCvCommand) => Promise<EditGlobalCvResponse> =
    async (command) => ({
      version: command.version + 1,
      updatedAt: "2026-12-21T10:00:00Z",
    });
  rewriteAnswer: string[] = ["Ligne proposée."];

  async saveCvDraft(command: SaveCvDraftCommand): Promise<void> {
    this.savedDrafts.push(command);
  }

  async completeCvDraft(
    command: CompleteCvDraftCommand,
  ): Promise<AiJobStartedResponse> {
    this.completed.push(command);
    return this.completeAnswer();
  }

  async rewriteText(command: RewriteTextCommand): Promise<string[]> {
    this.rewrites.push(command);
    return this.rewriteAnswer;
  }

  async transcribeAudio(command: TranscribeAudioCommand): Promise<string> {
    this.transcriptions.push(command);
    return "Texte transcrit.";
  }

  async startCvImport(
    command: StartCvImportCommand,
  ): Promise<AiJobStartedResponse> {
    this.imports.push(command);
    return { jobId: "job-import-1" };
  }

  async confirmCvImport(command: ConfirmCvImportCommand): Promise<void> {
    this.confirmed.push(command);
  }

  async editGlobalCv(
    command: EditGlobalCvCommand,
  ): Promise<EditGlobalCvResponse> {
    this.edits.push(command);
    return this.editAnswer(command);
  }

  async deleteGlobalCv(): Promise<void> {
    this.deletions++;
  }

  async requestCvImprovement(
    command: RequestCvImprovementCommand,
  ): Promise<RequestCvImprovementResponse> {
    this.improvements.push(command);
    return {
      jobId: `job-improve-${this.improvements.length}`,
      credits: command.sections.length === 1 ? 1 : 2,
    };
  }
}
