/** UC-031 : « Créer mon CV » ; la clé est gardée pour les renvois (aucun double débit). */
export interface CompleteCvDraftCommand {
  idempotencyKey: string;
}
