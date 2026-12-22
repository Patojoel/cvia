/** UC-046 : 3 crédits ; la clé est gardée pour les renvois (aucun double débit). */
export interface RequestPhotoRetouchCommand {
  attire: boolean;
  idempotencyKey: string;
}
